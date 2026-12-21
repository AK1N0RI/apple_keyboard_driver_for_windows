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
    private const uint KeyeventfUnicode = 0x0004;
    private const uint ImeCmodeNative = 0x0001;
    private const uint ImeCmodeKatakana = 0x0002;
    private static readonly int InputSize = Marshal.SizeOf<Input>();

    private readonly HookProc _hookProc;
    private readonly IntPtr _hookHandle;
    private readonly Dictionary<KeyCode, KeyCode> _activeMappings = [];
    private readonly HashSet<(uint ScanCode, bool IsExtended)> _activeUsSymbols = [];
    private readonly Input[] _inputBuffer = new Input[2];
    private KeyboardMapping _mapping;
    private bool _useUsKeyboardLayout;
    private bool _disposed;

    public event Action<Win32Exception>? MappingError;

    public KeyboardHook(KeyboardMapping mapping, bool useUsKeyboardLayout)
    {
        _mapping = mapping;
        _useUsKeyboardLayout = useUsKeyboardLayout;
        _hookProc = HookCallback;
        _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookProc, GetModuleHandle(null), 0);
        if (_hookHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void UpdateMapping(KeyboardMapping mapping, bool useUsKeyboardLayout)
    {
        _mapping = mapping;
        _useUsKeyboardLayout = useUsKeyboardLayout;
    }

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
            keyboardData.ScanCode,
            (keyboardData.Flags & LlkhfExtendedKey) != 0);
        var target = default(KeyCode);
        if (isDown && _activeUsSymbols.Contains(physicalKey))
        {
            if (TryGetUsCharacter(keyboardData, out var repeatedCharacter))
            {
                try
                {
                    SendUnicodeCharacter(repeatedCharacter);
                }
                catch (Win32Exception exception)
                {
                    MappingError?.Invoke(exception);
                }
            }

            return new IntPtr(1);
        }

        if (isDown)
        {
            if (!hasDefinedSource
                || (!_activeMappings.TryGetValue(source, out target)
                    && !_mapping.TryGetTarget(source, out target)))
            {
                if (TryGetUsCharacter(keyboardData, out var character))
                {
                    try
                    {
                        SendUnicodeCharacter(character);
                        _activeUsSymbols.Add(physicalKey);
                        return new IntPtr(1);
                    }
                    catch (Win32Exception exception)
                    {
                        MappingError?.Invoke(exception);
                        return CallNextHookEx(_hookHandle, code, wParam, lParam);
                    }
                }

                return CallNextHookEx(_hookHandle, code, wParam, lParam);
            }

            _activeMappings[source] = target;
        }
        else if (!hasDefinedSource || !_activeMappings.Remove(source, out target))
        {
            if (_activeUsSymbols.Remove(physicalKey))
            {
                return new IntPtr(1);
            }

            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        try
        {
            SendMappedKey(target, isDown);
            return new IntPtr(1);
        }
        catch (Win32Exception exception)
        {
            if (isDown)
            {
                _activeMappings.Remove(source);
            }

            MappingError?.Invoke(exception);
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }
    }

    private bool TryGetUsCharacter(KeyboardData keyboardData, out char character)
    {
        var isExtended = (keyboardData.Flags & LlkhfExtendedKey) != 0;
        if (!_useUsKeyboardLayout || IsShortcutModifierDown())
        {
            character = default;
            return false;
        }

        var isShiftPressed = (GetAsyncKeyState((int)KeyCode.Shift) & 0x8000) != 0;
        if (!UsKeyboardLayout.TryGetCharacter(
                keyboardData.ScanCode, isExtended, isShiftPressed, out character))
        {
            return false;
        }

        if (IsJapaneseImeInHiragana()
            && UsKeyboardLayout.TryGetJapaneseSymbol(character, out var symbol))
        {
            character = symbol;
        }

        return true;
    }

    private static bool IsJapaneseImeInHiragana()
    {
        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == IntPtr.Zero)
        {
            return false;
        }

        var threadId = GetWindowThreadProcessId(foregroundWindow, out _);
        var keyboardLayout = GetKeyboardLayout(threadId);
        if ((ushort)((nint)keyboardLayout & 0xFFFF) != 0x0411)
        {
            return false;
        }

        var inputContext = ImmGetContext(foregroundWindow);
        if (inputContext == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            return ImmGetOpenStatus(inputContext)
                && ImmGetConversionStatus(inputContext, out var conversionMode, out _)
                && (conversionMode & ImeCmodeNative) != 0
                && (conversionMode & ImeCmodeKatakana) == 0;
        }
        finally
        {
            _ = ImmReleaseContext(foregroundWindow, inputContext);
        }
    }

    private static bool IsShortcutModifierDown() =>
        IsKeyDown(KeyCode.Control)
        || IsKeyDown(KeyCode.LControl)
        || IsKeyDown(KeyCode.RControl)
        || IsKeyDown(KeyCode.Alt)
        || IsKeyDown(KeyCode.LAlt)
        || IsKeyDown(KeyCode.RAlt)
        || IsKeyDown(KeyCode.LWin)
        || IsKeyDown(KeyCode.RWin);

    private static bool IsKeyDown(KeyCode key) =>
        (GetAsyncKeyState((int)key) & 0x8000) != 0;

    private void SendMappedKey(KeyCode key, bool isDown)
    {
        var virtualKey = (ushort)key;
        var flags = isDown ? 0u : KeyeventfKeyup;
        if (key is KeyCode.LWin or KeyCode.RWin
            or KeyCode.RControl or KeyCode.RAlt
            or KeyCode.Insert or KeyCode.Delete or KeyCode.Home or KeyCode.End
            or KeyCode.PageUp or KeyCode.PageDown or KeyCode.Left or KeyCode.Right
            or KeyCode.Up or KeyCode.Down)
        {
            flags |= KeyeventfExtendedkey;
        }

        _inputBuffer[0] = new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput { VirtualKey = virtualKey, Flags = flags }
            }
        };
        if (SendInput(1, _inputBuffer, InputSize) != 1)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private void SendUnicodeCharacter(char character)
    {
        _inputBuffer[0] = new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    ScanCode = character,
                    Flags = KeyeventfUnicode
                }
            }
        };
        _inputBuffer[1] = new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    ScanCode = character,
                    Flags = KeyeventfUnicode | KeyeventfKeyup
                }
            }
        };
        if (SendInput(2, _inputBuffer, InputSize) != 2)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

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

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr windowHandle, out uint processId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr windowHandle);

    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmReleaseContext(IntPtr windowHandle, IntPtr inputContext);

    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmGetOpenStatus(IntPtr inputContext);

    [DllImport("imm32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ImmGetConversionStatus(
        IntPtr inputContext, out uint conversionMode, out uint sentenceMode);
}
