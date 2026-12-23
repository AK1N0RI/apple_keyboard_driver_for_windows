namespace AppleKeyboardRemapper.Core;

public static class UsKeyboardLayout
{
    private static readonly IReadOnlyDictionary<KeyCode, (char Unshifted, char Shifted)> KeyToCharacter =
        new Dictionary<KeyCode, (char, char)>
        {
            [KeyCode.D1] = ('1', '!'),
            [KeyCode.D2] = ('2', '@'),
            [KeyCode.D3] = ('3', '#'),
            [KeyCode.D4] = ('4', '$'),
            [KeyCode.D5] = ('5', '%'),
            [KeyCode.D6] = ('6', '^'),
            [KeyCode.D7] = ('7', '&'),
            [KeyCode.D8] = ('8', '*'),
            [KeyCode.D9] = ('9', '('),
            [KeyCode.D0] = ('0', ')'),
            [KeyCode.A] = ('a', 'A'),
            [KeyCode.B] = ('b', 'B'),
            [KeyCode.C] = ('c', 'C'),
            [KeyCode.D] = ('d', 'D'),
            [KeyCode.E] = ('e', 'E'),
            [KeyCode.F] = ('f', 'F'),
            [KeyCode.G] = ('g', 'G'),
            [KeyCode.H] = ('h', 'H'),
            [KeyCode.I] = ('i', 'I'),
            [KeyCode.J] = ('j', 'J'),
            [KeyCode.K] = ('k', 'K'),
            [KeyCode.L] = ('l', 'L'),
            [KeyCode.M] = ('m', 'M'),
            [KeyCode.N] = ('n', 'N'),
            [KeyCode.O] = ('o', 'O'),
            [KeyCode.P] = ('p', 'P'),
            [KeyCode.Q] = ('q', 'Q'),
            [KeyCode.R] = ('r', 'R'),
            [KeyCode.S] = ('s', 'S'),
            [KeyCode.T] = ('t', 'T'),
            [KeyCode.U] = ('u', 'U'),
            [KeyCode.V] = ('v', 'V'),
            [KeyCode.W] = ('w', 'W'),
            [KeyCode.X] = ('x', 'X'),
            [KeyCode.Y] = ('y', 'Y'),
            [KeyCode.Z] = ('z', 'Z'),
            [KeyCode.Minus] = ('-', '_'),
            [KeyCode.Equals] = ('=', '+'),
            [KeyCode.LeftBracket] = ('[', '{'),
            [KeyCode.RightBracket] = (']', '}'),
            [KeyCode.Backslash] = ('\\', '|'),
            [KeyCode.Semicolon] = (';', ':'),
            [KeyCode.Quote] = ('\'', '"'),
            [KeyCode.Backtick] = ('`', '~'),
            [KeyCode.Comma] = (',', '<'),
            [KeyCode.Period] = ('.', '>'),
            [KeyCode.Slash] = ('/', '?')
        };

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

    public static bool TryGetCharacter(KeyCode keyCode, bool isShifted, out char character)
    {
        if (KeyToCharacter.TryGetValue(keyCode, out var characters))
        {
            character = isShifted ? characters.Shifted : characters.Unshifted;
            return true;
        }

        character = default;
        return false;
    }
}
