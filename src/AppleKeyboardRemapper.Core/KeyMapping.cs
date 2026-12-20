namespace AppleKeyboardRemapper.Core;

public sealed record KeyMapping(KeyCode Source, KeyCode Target);

public sealed class KeyboardMapping
{
    private readonly IReadOnlyDictionary<KeyCode, KeyCode> _mappings;

    public KeyboardMapping(IEnumerable<KeyMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);

        var dictionary = new Dictionary<KeyCode, KeyCode>();
        foreach (var mapping in mappings)
        {
            if (mapping is null)
            {
                throw new ArgumentException("キー設定に空の項目が含まれています。", nameof(mappings));
            }

            if (!KeyCodeCatalog.IsDefined((ushort)mapping.Source)
                || !KeyCodeCatalog.IsDefined((ushort)mapping.Target))
            {
                throw new ArgumentException("キー設定に未対応のキーコードが含まれています。", nameof(mappings));
            }

            if (!dictionary.TryAdd(mapping.Source, mapping.Target))
            {
                throw new ArgumentException($"入力キー「{mapping.Source}」が重複しています。", nameof(mappings));
            }
        }

        _mappings = dictionary;
    }

    public bool TryGetTarget(KeyCode source, out KeyCode target)
    {
        if (_mappings.TryGetValue(source, out target))
        {
            return true;
        }

        var genericModifier = source switch
        {
            KeyCode.LShift or KeyCode.RShift => KeyCode.Shift,
            KeyCode.LControl or KeyCode.RControl => KeyCode.Control,
            KeyCode.LAlt or KeyCode.RAlt => KeyCode.Alt,
            KeyCode.LWin or KeyCode.RWin => KeyCode.Windows,
            _ => source
        };
        return genericModifier != source && _mappings.TryGetValue(genericModifier, out target);
    }
}
