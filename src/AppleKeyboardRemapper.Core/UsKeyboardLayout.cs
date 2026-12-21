namespace AppleKeyboardRemapper.Core;

public static class UsKeyboardLayout
{
    private static readonly IReadOnlyDictionary<uint, (char Normal, char Shifted)> SymbolKeys =
        new Dictionary<uint, (char Normal, char Shifted)>
        {
            [0x02] = ('1', '!'),
            [0x03] = ('2', '@'),
            [0x04] = ('3', '#'),
            [0x05] = ('4', '$'),
            [0x06] = ('5', '%'),
            [0x07] = ('6', '^'),
            [0x08] = ('7', '&'),
            [0x09] = ('8', '*'),
            [0x0A] = ('9', '('),
            [0x0B] = ('0', ')'),
            [0x0C] = ('-', '_'),
            [0x0D] = ('=', '+'),
            [0x1A] = ('[', '{'),
            [0x1B] = (']', '}'),
            [0x27] = (';', ':'),
            [0x28] = ('\'', '"'),
            [0x29] = ('`', '~'),
            [0x2B] = ('\\', '|'),
            [0x33] = (',', '<'),
            [0x34] = ('.', '>'),
            [0x35] = ('/', '?')
        };

    public static bool TryGetCharacter(
        uint scanCode,
        bool isExtended,
        bool isShiftPressed,
        out char character)
    {
        if (!isExtended && SymbolKeys.TryGetValue(scanCode, out var symbols))
        {
            character = isShiftPressed ? symbols.Shifted : symbols.Normal;
            return true;
        }

        character = default;
        return false;
    }

    public static bool TryGetJapanesePunctuation(char character, out char punctuation)
    {
        punctuation = character switch
        {
            ',' => '、',
            '.' => '。',
            _ => default
        };
        return punctuation != default;
    }

    public static bool TryGetJapaneseSymbol(char character, out char symbol)
    {
        if (TryGetJapanesePunctuation(character, out symbol))
        {
            return true;
        }

        if (character is >= '!' and <= '/'
            or >= ':' and <= '@'
            or >= '[' and <= '`'
            or >= '{' and <= '~')
        {
            symbol = (char)(character + 0xFEE0);
            return true;
        }

        symbol = default;
        return false;
    }
}
