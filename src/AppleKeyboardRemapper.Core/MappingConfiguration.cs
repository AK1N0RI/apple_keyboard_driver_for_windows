namespace AppleKeyboardRemapper.Core;

public sealed class MappingConfiguration
{
    public List<KeyMapping> Mappings { get; init; } = [];
    public bool UseUsKeyboardLayout { get; init; } = true;

    public static MappingConfiguration CreateDefault() => new()
    {
        Mappings =
        [
            new KeyMapping(KeyCode.LWin, KeyCode.ImeOn),
            new KeyMapping(KeyCode.RWin, KeyCode.ImeOff),
            new KeyMapping(KeyCode.LAlt, KeyCode.LWin)
        ]
    };
}
