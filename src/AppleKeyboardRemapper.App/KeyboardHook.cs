using System.ComponentModel;
using System.Runtime.InteropServices;
using AppleKeyboardRemapper.Core;

namespace AppleKeyboardRemapper.App;

internal sealed class KeyboardHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private const uint LlkhfInjected = 0x00000010;
    private const uint LlkhfExtendedKey = 0x00000001;
    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfExtendedkey = 0x0001;
    private const uint ImeCmodeNative = 0x0001;
    private const uint ImeCmodeKatakana = 0x0002;
    private const uint ImeCmodeRoman = 0x0010;
    private static readonly int InputSize = Marshal.SizeOf<Input>();

    private readonly HookProc _hookProc;
    private readonly IntPtr _hookHandle;
    private readonly Dictionary<(uint ScanCode, bool IsExtended), ActiveMapping> _activeMappings = [];
    private readonly Input[] _inputBuffer = new Input[3];
    private KeyboardMapping _mapping;
    private bool _disposed;

    public event Action<Win32Exception>? MappingError;

    public KeyboardHook(KeyboardMapping mapping)
    {
        _mapping = mapping;
        _hookProc = HookCallback;
        _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookProc, GetModuleHandle(null), 0);
        if (_hookHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void UpdateMapping(KeyboardMapping mapping) => _mapping = mapping;

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0)
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var message = wParam.ToInt32();
        var isDown = message is WmKeyDown or WmSysKeyDown;
        var isUp = message is WmKeyUp or WmSysKeyUp;
        if (!isDown && !isUp)
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var keyboardData = Marshal.PtrToStructure<KeyboardData>(lParam);
        if ((keyboardData.Flags & LlkhfInjected) != 0)
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var hasDefinedSource = KeyCodeCatalog.IsDefined(keyboardData.VirtualKey);
        var source = hasDefinedSource ? (KeyCode)keyboardData.VirtualKey : default;
        var physicalKey = (
            ScanCode: keyboardData.ScanCode,
            IsExtended: (keyboardData.Flags & LlkhfExtendedKey) != 0);
        var target = default(KeyCode);
        bool? targetShift = null;
        if (isDown)
        {
            if (_activeMappings.TryGetValue(physicalKey, out var activeMapping))
            {
                target = activeMapping.Target;
                targetShift = activeMapping.TargetShift;
            }
            else if (hasDefinedSource && _mapping.TryGetTarget(source, out target))
            {
                _activeMappings[physicalKey] = new ActiveMapping(target, null);
            }
            else if (UsKeyboardLayout.TryGetVirtualKey(
                         keyboardData.ScanCode, physicalKey.IsExtended, out var usKey)
                     && TryTranslateUsCharacter(usKey, IsShiftDown(), out target, out var translatedShift))
            {
                if (target == source && translatedShift == IsShiftDown())
                {
                    return CallNextHookEx(_hookHandle, code, wParam, lParam);
                }

                targetShift = translatedShift;
                _activeMappings[physicalKey] = new ActiveMapping(target, targetShift);
            }
            else if (UsKeyboardLayout.TryGetVirtualKey(
                         keyboardData.ScanCode, physicalKey.IsExtended, out usKey)
                     && (!hasDefinedSource || usKey != source))
            {
                target = usKey;
                _activeMappings[physicalKey] = new ActiveMapping(target, null);
            }
            else if (source == KeyCode.Kana)
            {
                return new IntPtr(1);
            }
            else
            {
                return CallNextHookEx(_hookHandle, code, wParam, lParam);
            }
        }
        else if (!_activeMappings.Remove(physicalKey, out var activeMapping))
        {
            return source == KeyCode.Kana
                ? new IntPtr(1)
                : CallNextHookEx(_hookHandle, code, wParam, lParam);
        }
        else
        {
            target = activeMapping.Target;
            targetShift = activeMapping.TargetShift;
        }

        if (isDown && target == KeyCode.ImeOn)
        {
            SetJapaneseRomanInputMode();
        }

        try
        {
            SendMappedKey(target, isDown, targetShift);
            return new IntPtr(1);
        }
        catch (Win32Exception exception)
        {
            if (isDown)
            {
                _activeMappings.Remove(physicalKey);
            }

            MappingError?.Invoke(exception);
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }
    }

    private void SetJapaneseRomanInputMode()
    {
        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == IntPtr.Zero)
        {
            return;
        }

        var threadId = GetWindowThreadProcessId(foregroundWindow, out _);
        if ((ushort)((nint)GetKeyboardLayout(threadId) & 0xFFFF) != 0x0411)
        {
            return;
        }

        var inputContext = ImmGetContext(foregroundWindow);
        if (inputContext == IntPtr.Zero)
        {
            MappingError?.Invoke(CreateImeModeError());
            return;
        }

        try
        {
            if (!ImmGetConversionStatus(inputContext, out var conversionMode, out var sentenceMode))
            {
                MappingError?.Invoke(CreateImeModeError());
                return;
            }

            var romanMode = (conversionMode | ImeCmodeNative | ImeCmodeRoman) & ~ImeCmodeKatakana;
            if (romanMode != conversionMode
                && !ImmSetConversionStatus(inputContext, romanMode, sentenceMode))
            {
                MappingError?.Invoke(CreateImeModeError());
            }
        }
        finally
        {
            _ = ImmReleaseContext(foregroundWindow, inputContext);
        }
    }

    private static Win32Exception CreateImeModeError()
    {
        const string message = "日本語IMEをローマ字入力に設定できませんでした。";
        var errorCode = Marshal.GetLastWin32Error();
        return errorCode == 0
            ? new Win32Exception(message)
            : new Win32Exception(errorCode, message);
    }

    private void SendMappedKey(KeyCode key, bool isDown)
        => SendMappedKey(key, isDown, null);

    private void SendMappedKey(KeyCode key, bool isDown, bool? requiredShift)
    {
        var shiftIsDown = IsShiftDown();
        var adjustShift = isDown && requiredShift.HasValue && requiredShift.Value != shiftIsDown;
        var count = 0;
        if (adjustShift)
        {
            _inputBuffer[count++] = CreateKeyInput(KeyCode.Shift, requiredShift!.Value);
        }

        _inputBuffer[count++] = CreateKeyInput(key, isDown);
        if (adjustShift)
        {
            _inputBuffer[count++] = CreateKeyInput(KeyCode.Shift, shiftIsDown);
        }

        if (SendInput((uint)count, _inputBuffer, InputSize) != count)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static Input CreateKeyInput(KeyCode key, bool isDown)
    {
        var flags = isDown ? 0u : KeyeventfKeyup;
        if (key is KeyCode.LWin or KeyCode.RWin
            or KeyCode.RControl or KeyCode.RAlt
            or KeyCode.Insert or KeyCode.Delete or KeyCode.Home or KeyCode.End
            or KeyCode.PageUp or KeyCode.PageDown or KeyCode.Left or KeyCode.Right
            or KeyCode.Up or KeyCode.Down)
        {
            flags |= KeyeventfExtendedkey;
        }

        return new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput { VirtualKey = (ushort)key, Flags = flags }
            }
        };
    }

    private static bool TryTranslateUsCharacter(
        KeyCode usKey,
        bool isShifted,
        out KeyCode target,
        out bool targetShift)
    {
        target = default;
        targetShift = false;
        if (!UsKeyboardLayout.TryGetCharacter(usKey, isShifted, out var character))
        {
            return false;
        }

        var mappedKey = VkKeyScanEx(character, GetForegroundKeyboardLayout());
        if (mappedKey == -1)
        {
            return false;
        }

        var shiftState = (byte)((ushort)mappedKey >> 8);
        var virtualKey = (byte)mappedKey;
        if (shiftState > 1 || !KeyCodeCatalog.IsDefined(virtualKey))
        {
            return false;
        }

        target = (KeyCode)virtualKey;
        targetShift = (shiftState & 1) != 0;
        return true;
    }

    private static IntPtr GetForegroundKeyboardLayout()
    {
        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == IntPtr.Zero)
        {
            return GetKeyboardLayout(0);
        }

        var threadId = GetWindowThreadProcessId(foregroundWindow, out _);
        return GetKeyboardLayout(threadId);
    }

    private static bool IsShiftDown() => GetAsyncKeyState((int)KeyCode.Shift) < 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (!UnhookWindowsHookEx(_hookHandle))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    private readonly record struct ActiveMapping(KeyCode Target, bool? TargetShift);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardData
    {
        public uint VirtualKey;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KeyboardInput Keyboard;

        [FieldOffset(0)]
        public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookId, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] Input[] inputs, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr windowHandle, out uint processId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern short VkKeyScanEx(char character, IntPtr keyboardLayout);

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr windowHandle);

    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmReleaseContext(IntPtr windowHandle, IntPtr inputContext);

    [DllImport("imm32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmGetConversionStatus(
        IntPtr inputContext, out uint conversionMode, out uint sentenceMode);

    [DllImport("imm32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmSetConversionStatus(
        IntPtr inputContext, uint conversionMode, uint sentenceMode);
}
