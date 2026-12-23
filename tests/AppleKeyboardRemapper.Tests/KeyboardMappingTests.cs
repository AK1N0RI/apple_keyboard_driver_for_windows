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

    [Theory]
    [InlineData(0x02, false, KeyCode.D1)]
    [InlineData(0x03, false, KeyCode.D2)]
    [InlineData(0x04, false, KeyCode.D3)]
    [InlineData(0x05, false, KeyCode.D4)]
    [InlineData(0x06, false, KeyCode.D5)]
    [InlineData(0x07, false, KeyCode.D6)]
    [InlineData(0x08, false, KeyCode.D7)]
    [InlineData(0x09, false, KeyCode.D8)]
    [InlineData(0x0A, false, KeyCode.D9)]
    [InlineData(0x0B, false, KeyCode.D0)]
    [InlineData(0x0C, false, KeyCode.Minus)]
    [InlineData(0x0D, false, KeyCode.Equals)]
    [InlineData(0x10, false, KeyCode.Q)]
    [InlineData(0x11, false, KeyCode.W)]
    [InlineData(0x12, false, KeyCode.E)]
    [InlineData(0x13, false, KeyCode.R)]
    [InlineData(0x14, false, KeyCode.T)]
    [InlineData(0x15, false, KeyCode.Y)]
    [InlineData(0x16, false, KeyCode.U)]
    [InlineData(0x17, false, KeyCode.I)]
    [InlineData(0x18, false, KeyCode.O)]
    [InlineData(0x19, false, KeyCode.P)]
    [InlineData(0x1A, false, KeyCode.LeftBracket)]
    [InlineData(0x1B, false, KeyCode.RightBracket)]
    [InlineData(0x1E, false, KeyCode.A)]
    [InlineData(0x1F, false, KeyCode.S)]
    [InlineData(0x20, false, KeyCode.D)]
    [InlineData(0x21, false, KeyCode.F)]
    [InlineData(0x22, false, KeyCode.G)]
    [InlineData(0x23, false, KeyCode.H)]
    [InlineData(0x24, false, KeyCode.J)]
    [InlineData(0x25, false, KeyCode.K)]
    [InlineData(0x26, false, KeyCode.L)]
    [InlineData(0x27, false, KeyCode.Semicolon)]
    [InlineData(0x28, false, KeyCode.Quote)]
    [InlineData(0x29, false, KeyCode.Backtick)]
    [InlineData(0x2B, false, KeyCode.Backslash)]
    [InlineData(0x2C, false, KeyCode.Z)]
    [InlineData(0x2D, false, KeyCode.X)]
    [InlineData(0x2E, false, KeyCode.C)]
    [InlineData(0x2F, false, KeyCode.V)]
    [InlineData(0x30, false, KeyCode.B)]
    [InlineData(0x31, false, KeyCode.N)]
    [InlineData(0x32, false, KeyCode.M)]
    [InlineData(0x33, false, KeyCode.Comma)]
    [InlineData(0x34, false, KeyCode.Period)]
    [InlineData(0x35, false, KeyCode.Slash)]
    public void UsKeyboardLayoutMapsPhysicalScanCodesToVirtualKeys(
        uint scanCode,
        bool isExtended,
        KeyCode expected)
    {
        Assert.True(UsKeyboardLayout.TryGetVirtualKey(scanCode, isExtended, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void UsKeyboardLayoutDoesNotMapUnknownOrExtendedScanCodes()
    {
        Assert.False(UsKeyboardLayout.TryGetVirtualKey(0x33, isExtended: true, out _));
        Assert.False(UsKeyboardLayout.TryGetVirtualKey(0x7F, isExtended: false, out _));
    }

    [Fact]
    public void UsKeyboardLayoutReturnsEveryPrintedCharacter()
    {
        var digitKeys = new[]
        {
            KeyCode.D0, KeyCode.D1, KeyCode.D2, KeyCode.D3, KeyCode.D4,
            KeyCode.D5, KeyCode.D6, KeyCode.D7, KeyCode.D8, KeyCode.D9
        };
        const string digits = "0123456789";
        const string shiftedDigits = ")!@#$%^&*(";
        var symbolKeys = new[]
        {
            KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket,
            KeyCode.Backslash, KeyCode.Semicolon, KeyCode.Quote, KeyCode.Backtick,
            KeyCode.Comma, KeyCode.Period, KeyCode.Slash
        };
        const string symbols = "-=[]\\;'`,./";
        const string shiftedSymbols = "_+{}|:\"~<>?";

        for (var index = 0; index < 26; index++)
        {
            var key = (KeyCode)((ushort)KeyCode.A + index);
            AssertCharacter(key, false, (char)('a' + index));
            AssertCharacter(key, true, (char)('A' + index));
        }

        for (var index = 0; index < digitKeys.Length; index++)
        {
            AssertCharacter(digitKeys[index], false, digits[index]);
            AssertCharacter(digitKeys[index], true, shiftedDigits[index]);
        }

        for (var index = 0; index < symbolKeys.Length; index++)
        {
            AssertCharacter(symbolKeys[index], false, symbols[index]);
            AssertCharacter(symbolKeys[index], true, shiftedSymbols[index]);
        }

        Assert.False(UsKeyboardLayout.TryGetCharacter(KeyCode.Space, false, out _));
    }

    private static void AssertCharacter(KeyCode keyCode, bool isShifted, char expected)
    {
        Assert.True(UsKeyboardLayout.TryGetCharacter(keyCode, isShifted, out var actual));
        Assert.Equal(expected, actual);
    }
}
