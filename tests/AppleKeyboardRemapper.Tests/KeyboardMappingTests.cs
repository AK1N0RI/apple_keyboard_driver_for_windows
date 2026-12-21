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
        Assert.True(configuration.UseUsKeyboardLayout);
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
        Assert.True(loaded.UseUsKeyboardLayout);
        Assert.True(mapping.TryGetTarget(KeyCode.LWin, out var imeOn));
        Assert.Equal(KeyCode.ImeOn, imeOn);
        Assert.True(mapping.TryGetTarget(KeyCode.RWin, out var eisu));
        Assert.Equal(KeyCode.ImeOff, eisu);
        Assert.True(mapping.TryGetTarget(KeyCode.LAlt, out var leftOption));
        Assert.Equal(KeyCode.LWin, leftOption);
    }

    [Theory]
    [InlineData(0x03, false, '2')]
    [InlineData(0x03, true, '@')]
    [InlineData(0x1A, false, '[')]
    [InlineData(0x1A, true, '{')]
    [InlineData(0x2B, false, '\\')]
    [InlineData(0x2B, true, '|')]
    public void UsKeyboardLayoutProducesUsSymbolCharacters(
        uint scanCode,
        bool isShiftPressed,
        char expected)
    {
        Assert.True(UsKeyboardLayout.TryGetCharacter(
            scanCode, isExtended: false, isShiftPressed, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void UsKeyboardLayoutDoesNotConvertExtendedOrNonSymbolKeys()
    {
        Assert.False(UsKeyboardLayout.TryGetCharacter(
            0x1A, isExtended: true, isShiftPressed: false, out _));
        Assert.False(UsKeyboardLayout.TryGetCharacter(
            0x10, isExtended: false, isShiftPressed: false, out _));
    }

    [Theory]
    [InlineData(',', '、')]
    [InlineData('.', '。')]
    [InlineData('7', '\0')]
    [InlineData('a', '\0')]
    public void UsKeyboardLayoutConvertsJapanesePunctuation(
        char character,
        char expected)
    {
        var converted = UsKeyboardLayout.TryGetJapanesePunctuation(character, out var punctuation);
        Assert.Equal(expected != '\0', converted);
        if (converted)
        {
            Assert.Equal(expected, punctuation);
        }
    }

    [Theory]
    [InlineData('!', '！')]
    [InlineData('@', '＠')]
    [InlineData('?', '？')]
    [InlineData(':', '：')]
    [InlineData(',', '，')]
    [InlineData('.', '．')]
    [InlineData('a', '\0')]
    public void UsKeyboardLayoutConvertsSymbolsToJapaneseFullWidth(
        char character,
        char expected)
    {
        var converted = UsKeyboardLayout.TryGetJapaneseSymbol(character, out var symbol);
        Assert.Equal(expected != '\0', converted);
        if (converted)
        {
            Assert.Equal(expected, symbol);
        }
    }
}
