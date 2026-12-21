using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using AppleKeyboardRemapper.Core;

namespace AppleKeyboardRemapper.App;

public partial class MainWindow : Window
{
    private readonly SettingsStore _settingsStore = new();
    private KeyboardHook? _keyboardHook;

    public ObservableCollection<KeyMappingRow> Mappings { get; } = [];
    public IReadOnlyList<KeyOption> InputKeyOptions { get; } = Enum.GetValues<KeyCode>()
        .Select(code => code == KeyCode.LWin ? KeyCode.Windows : code)
        .Distinct()
        .Select(code => new KeyOption(code, KeyLabel.For(code)))
        .OrderBy(option => option.Label, StringComparer.CurrentCulture)
        .ToArray();
    public IReadOnlyList<KeyOption> TargetKeyOptions { get; } = Enum.GetValues<KeyCode>()
        .Where(code => code != KeyCode.Kana)
        .Select(code => code == KeyCode.LWin ? KeyCode.Windows : code)
        .Distinct()
        .Select(code => new KeyOption(code, KeyLabel.For(code)))
        .OrderBy(option => option.Label, StringComparer.CurrentCulture)
        .ToArray();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        MappingConfiguration configuration;
        try
        {
            configuration = _settingsStore.Load();
            _ = new KeyboardMapping(configuration.Mappings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                           or JsonException or ArgumentException)
        {
            MessageBox.Show(
                $"設定ファイルを読み込めませんでした。既定の設定で起動します。\n{exception.Message}",
                "設定の読み込みエラー", MessageBoxButton.OK, MessageBoxImage.Warning);
            configuration = MappingConfiguration.CreateDefault();
        }

        foreach (var mapping in configuration.Mappings)
        {
            Mappings.Add(new KeyMappingRow(mapping.Source, mapping.Target));
        }

        UsKeyboardLayoutCheckBox.IsChecked = configuration.UseUsKeyboardLayout;
        _keyboardHook = new KeyboardHook(
            new KeyboardMapping(configuration.Mappings), configuration.UseUsKeyboardLayout);
        _keyboardHook.MappingError += error =>
            Dispatcher.BeginInvoke(() => StatusText.Text = $"キー入力の変換に失敗しました: {error.Message}");
        StatusText.Text = "キー変換は有効です。設定を変更した場合は保存して適用してください。";
    }

    private void AddMapping_Click(object sender, RoutedEventArgs e)
    {
        var source = Enum.GetValues<KeyCode>()
            .FirstOrDefault(code => Mappings.All(mapping => mapping.Source != code));
        Mappings.Add(new KeyMappingRow(source, source));
        MappingsGrid.SelectedItem = Mappings[^1];
    }

    private void RemoveMapping_Click(object sender, RoutedEventArgs e)
    {
        if (MappingsGrid.SelectedItem is KeyMappingRow selected)
        {
            Mappings.Remove(selected);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        MappingsGrid.CommitEdit();
        MappingsGrid.CommitEdit();

        var configuration = new MappingConfiguration
        {
            Mappings = Mappings.Select(mapping => new KeyMapping(mapping.Source, mapping.Target)).ToList(),
            UseUsKeyboardLayout = UsKeyboardLayoutCheckBox.IsChecked == true
        };

        try
        {
            var keyboardMapping = new KeyboardMapping(configuration.Mappings);
            _settingsStore.Save(configuration);
            _keyboardHook?.UpdateMapping(keyboardMapping, configuration.UseUsKeyboardLayout);
            StatusText.Text = "設定を保存し、キー変換に適用しました。";
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(exception.Message, "設定エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"設定を保存できませんでした。\n{exception.Message}",
                "保存エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _keyboardHook?.Dispose();
        base.OnClosed(e);
    }
}

public sealed class KeyMappingRow(KeyCode source, KeyCode target) : INotifyPropertyChanged
{
    private KeyCode _source = source;
    private KeyCode _target = target;

    public KeyCode Source
    {
        get => _source;
        set
        {
            if (_source == value) return;
            _source = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Source)));
        }
    }

    public KeyCode Target
    {
        get => _target;
        set
        {
            if (_target == value) return;
            _target = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Target)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed record KeyOption(KeyCode Code, string Label);

internal static class KeyLabel
{
    public static string For(KeyCode code) => code switch
    {
        KeyCode.RWin => "右Command / 右Windows",
        KeyCode.Windows => "Windows",
        KeyCode.LAlt => "左Option / 左Alt",
        KeyCode.RAlt => "右Option / 右Alt",
        KeyCode.Kana => "かな (Kana)",
        KeyCode.ImeOn => "日本語入力 (IME ON)",
        KeyCode.ImeOff => "英数 (IME OFF)",
        KeyCode.Oem102 => "追加記号キー (OEM 102)",
        KeyCode.D0 => "0",
        KeyCode.D1 => "1",
        KeyCode.D2 => "2",
        KeyCode.D3 => "3",
        KeyCode.D4 => "4",
        KeyCode.D5 => "5",
        KeyCode.D6 => "6",
        KeyCode.D7 => "7",
        KeyCode.D8 => "8",
        KeyCode.D9 => "9",
        _ => code.ToString()
    };
}
