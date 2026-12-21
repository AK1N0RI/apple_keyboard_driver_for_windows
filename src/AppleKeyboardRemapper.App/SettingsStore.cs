using System.IO;
using System.Text.Json;
using AppleKeyboardRemapper.Core;

namespace AppleKeyboardRemapper.App;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AppleKeyboardRemapper",
        "settings.json");

    public MappingConfiguration Load()
    {
        if (!File.Exists(FilePath))
        {
            return MappingConfiguration.CreateDefault();
        }

        var configuration = JsonSerializer.Deserialize<MappingConfiguration>(File.ReadAllText(FilePath))
            ?? throw new JsonException("設定ファイルが空です。");
        _ = new KeyboardMapping(configuration.Mappings);
        var mappings = configuration.Mappings
            .Select(mapping => mapping.Target == KeyCode.Kana
                ? mapping with { Target = KeyCode.ImeOn }
                : mapping)
            .ToList();
        return new MappingConfiguration
        {
            Mappings = mappings,
            UseUsKeyboardLayout = configuration.UseUsKeyboardLayout
        };
    }

    public void Save(MappingConfiguration configuration)
    {
        _ = new KeyboardMapping(configuration.Mappings);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(configuration, JsonOptions));
    }
}
