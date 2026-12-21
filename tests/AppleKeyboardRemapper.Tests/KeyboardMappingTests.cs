using AppleKeyboardRemapper.Core;
using System.Text.Json;

namespace AppleKeyboardRemapper.Tests;

public sealed class KeyboardMappingTests
{
    [Fact]
    public void KeyCodeCatalogRecognizesOnlyDefinedVirtualKeyCodes()
    {
        foreach (var keyCode in Enum.GetValues<KeyCode>())
        {
            Assert.True(KeyCodeCatalog.IsDefined((ushort)keyCode));
        }

        Assert.False(KeyCodeCatalog.IsDefined(0));
        Assert.False(KeyCodeCatalog.IsDefined(0x17));
        Assert.False(KeyCodeCatalog.IsDefined(0x100));
    }

    [Fact]
    public void DefaultConfigurationMapsCommandKeysToJapaneseImeKeys()
    {
        var configuration = MappingConfiguration.CreateDefault();
        var mapping = new KeyboardMapping(configuration.Mappings);

        Assert.True(mapping.TryGetTarget(KeyCode.LWin, out var imeOn));
        Assert.Equal(KeyCode.ImeOn, imeOn);
        Assert.True(mapping.TryGetTarget(KeyCode.RWin, out var eisu));
        Assert.Equal(KeyCode.ImeOff, eisu);
        Assert.True(mapping.TryGetTarget(KeyCode.LAlt, out var leftOption));
        Assert.Equal(KeyCode.LWin, leftOption);
    }

    [Fact]
    public void CustomMappingsTranslateKeysAndLeaveUnmappedKeysAlone()
    {
        var mapping = new KeyboardMapping([new KeyMapping(KeyCode.Semicolon, KeyCode.B)]);

        Assert.True(mapping.TryGetTarget(KeyCode.Semicolon, out var target));
        Assert.Equal(KeyCode.B, target);
        Assert.False(mapping.TryGetTarget(KeyCode.A, out _));
    }

    [Fact]
    public void GenericModifierMappingsApplyToLeftAndRightKeysUnlessOverridden()
    {
        var mapping = new KeyboardMapping(
        [
            new KeyMapping(KeyCode.Shift, KeyCode.A),
            new KeyMapping(KeyCode.RShift, KeyCode.B)
        ]);

        Assert.True(mapping.TryGetTarget(KeyCode.LShift, out var left));
        Assert.Equal(KeyCode.A, left);
        Assert.True(mapping.TryGetTarget(KeyCode.RShift, out var right));
        Assert.Equal(KeyCode.B, right);
    }

    [Fact]
    public void GenericWindowsMappingAppliesToLeftAndRightWindowsKeys()
    {
        var mapping = new KeyboardMapping(
        [
            new KeyMapping(KeyCode.Windows, KeyCode.A),
            new KeyMapping(KeyCode.RWin, KeyCode.B)
        ]);

        Assert.True(mapping.TryGetTarget(KeyCode.LWin, out var left));
        Assert.Equal(KeyCode.A, left);
        Assert.True(mapping.TryGetTarget(KeyCode.RWin, out var right));
        Assert.Equal(KeyCode.B, right);
    }

    [Fact]
    public void DuplicateSourceKeysAreRejected()
    {
        var mappings = new[]
        {
            new KeyMapping(KeyCode.A, KeyCode.B),
            new KeyMapping(KeyCode.A, KeyCode.C)
        };

        Assert.Throws<ArgumentException>(() => new KeyboardMapping(mappings));
    }

    [Fact]
    public void ConfigurationCanBeSavedAndLoadedWithoutChangingMappings()
    {
        var original = MappingConfiguration.CreateDefault();
        var json = JsonSerializer.Serialize(original);
        var loaded = JsonSerializer.Deserialize<MappingConfiguration>(json);

        Assert.NotNull(loaded);
        var mapping = new KeyboardMapping(loaded.Mappings);
        Assert.True(mapping.TryGetTarget(KeyCode.LWin, out var imeOn));
        Assert.Equal(KeyCode.ImeOn, imeOn);
        Assert.True(mapping.TryGetTarget(KeyCode.RWin, out var eisu));
        Assert.Equal(KeyCode.ImeOff, eisu);
        Assert.True(mapping.TryGetTarget(KeyCode.LAlt, out var leftOption));
        Assert.Equal(KeyCode.LWin, leftOption);
    }
}
