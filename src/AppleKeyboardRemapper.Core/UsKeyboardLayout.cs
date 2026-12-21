namespace AppleKeyboardRemapper.Core;

public static class UsKeyboardLayout
{
    private static readonly IReadOnlyDictionary<uint, KeyCode> ScanCodeToVirtualKey =
        new Dictionary<uint, KeyCode>
        {
            [0x02] = KeyCode.D1,
            [0x03] = KeyCode.D2,
            [0x04] = KeyCode.D3,
            [0x05] = KeyCode.D4,
            [0x06] = KeyCode.D5,
            [0x07] = KeyCode.D6,
            [0x08] = KeyCode.D7,
            [0x09] = KeyCode.D8,
            [0x0A] = KeyCode.D9,
            [0x0B] = KeyCode.D0,
            [0x0C] = KeyCode.Minus,
            [0x0D] = KeyCode.Equals,
            [0x10] = KeyCode.Q,
            [0x11] = KeyCode.W,
            [0x12] = KeyCode.E,
            [0x13] = KeyCode.R,
            [0x14] = KeyCode.T,
            [0x15] = KeyCode.Y,
            [0x16] = KeyCode.U,
            [0x17] = KeyCode.I,
            [0x18] = KeyCode.O,
            [0x19] = KeyCode.P,
            [0x1A] = KeyCode.LeftBracket,
            [0x1B] = KeyCode.RightBracket,
            [0x1E] = KeyCode.A,
            [0x1F] = KeyCode.S,
            [0x20] = KeyCode.D,
            [0x21] = KeyCode.F,
            [0x22] = KeyCode.G,
            [0x23] = KeyCode.H,
            [0x24] = KeyCode.J,
            [0x25] = KeyCode.K,
            [0x26] = KeyCode.L,
            [0x27] = KeyCode.Semicolon,
            [0x28] = KeyCode.Quote,
            [0x29] = KeyCode.Backtick,
            [0x2B] = KeyCode.Backslash,
            [0x2C] = KeyCode.Z,
            [0x2D] = KeyCode.X,
            [0x2E] = KeyCode.C,
            [0x2F] = KeyCode.V,
            [0x30] = KeyCode.B,
            [0x31] = KeyCode.N,
            [0x32] = KeyCode.M,
            [0x33] = KeyCode.Comma,
            [0x34] = KeyCode.Period,
            [0x35] = KeyCode.Slash
        };

    public static bool TryGetVirtualKey(uint scanCode, bool isExtended, out KeyCode keyCode)
    {
        if (!isExtended && ScanCodeToVirtualKey.TryGetValue(scanCode, out keyCode))
        {
            return true;
        }

        keyCode = default;
        return false;
    }
}
