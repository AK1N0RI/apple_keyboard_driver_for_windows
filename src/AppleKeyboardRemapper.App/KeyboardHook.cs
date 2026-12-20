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
    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfExtendedkey = 0x0001;
    private static readonly int InputSize = Marshal.SizeOf<Input>();

    private readonly HookProc _hookProc;
    private readonly IntPtr _hookHandle;
    private readonly Dictionary<KeyCode, KeyCode> _activeMappings = [];
    private readonly Input[] _inputBuffer = new Input[1];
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
        if ((keyboardData.Flags & LlkhfInjected) != 0
            || !KeyCodeCatalog.IsDefined(keyboardData.VirtualKey))
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var source = (KeyCode)keyboardData.VirtualKey;
        KeyCode target;
        if (isDown)
        {
            if (!_activeMappings.TryGetValue(source, out target)
                && !_mapping.TryGetTarget(source, out target))
            {
                return CallNextHookEx(_hookHandle, code, wParam, lParam);
            }

            _activeMappings[source] = target;
        }
        else if (!_activeMappings.Remove(source, out target))
        {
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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
