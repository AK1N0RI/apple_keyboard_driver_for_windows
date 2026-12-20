namespace AppleKeyboardRemapper.Core;

public sealed class MappingConfiguration
{
    public List<KeyMapping> Mappings { get; init; } = [];

    public static MappingConfiguration CreateDefault() => new()
    {
        Mappings =
        [
            new KeyMapping(KeyCode.LWin, KeyCode.Kana),
            new KeyMapping(KeyCode.RWin, KeyCode.ImeOff)
        ]
    };
}
