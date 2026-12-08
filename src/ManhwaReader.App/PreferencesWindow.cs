using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using ManhwaReader.App.Localization;
using ManhwaReader.App.Settings;

namespace ManhwaReader.App;

/// <summary>Dialog delle preferenze: scorrimento, memoria, aspetto, lingua e avvio.</summary>
public sealed class PreferencesWindow : Window
{
    private static readonly Brush PanelBrush = Freeze(Color.FromRgb(0x24, 0x24, 0x24));
    private static readonly Brush FrameBrush = Freeze(Color.FromRgb(0x3A, 0x3A, 0x3A));
    private static readonly Brush DimBrush = Freeze(Color.FromRgb(0x9A, 0x9A, 0x9A));

    private readonly AppSettings _draft;
    private readonly List<(Slider Slider, string Suffix, Action<double> Apply)> _numbers = new();
    private readonly List<(Button Button, string Tag)> _backgroundButtons = new();
    private readonly TextBox _startFolder = new();
    private readonly Button _languageButton = new();
    private readonly ListBox _languageList = new();
    private Popup? _languagePopup;
    private bool _cancelRequested;

    public PreferencesWindow(AppSettings draft)
    {
        _draft = draft;

        Title = Strings.Get("prefs.title");
        Icon = AppIcon.Window;
        FlowDirection = Strings.FlowDirection;
        Width = 700;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = Freeze(Color.FromRgb(0x1B, 0x1B, 0x1B));
        Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        FontSize = 13;

        Content = BuildContent();

        // I controlli che dipendono dallo stato vanno inizializzati a finestra caricata.
        Loaded += (_, _) => ApplyInitialState();
    }

    public AppSettings? Result { get; private set; }

    /// <summary>Imposta la selezione iniziale dei controlli (chiamato anche dal render diagnostico).</summary>
    internal void ApplyInitialState()
    {
        UpdateBackgroundButtons();
        SelectLanguageOption(_draft.Language);
    }

    private UIElement BuildContent()
    {
        var root = new DockPanel
        {
            Margin = new Thickness(24, 20, 24, 18),
            Background = Freeze(Color.FromRgb(0x1B, 0x1B, 0x1B)),
        };

        TextElement.SetForeground(root, Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6)));

        var buttons = BuildButtons();
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);

        var content = new StackPanel();
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Content = content,
        };
        root.Children.Add(scroll);

        content.Children.Add(Section(Strings.Get("prefs.section.scroll")));
        AddNumber(content, Strings.Get("prefs.arrow"), 20, 300, _draft.ArrowStepPixels, "px",
            value => _draft.ArrowStepPixels = value);
        AddNumber(content, Strings.Get("prefs.wheel"), 40, 400, _draft.WheelStepPixels, "px",
            value => _draft.WheelStepPixels = value);
        AddNumber(content, Strings.Get("prefs.page"), 30, 100, _draft.PageStepRatio * 100, "%",
            value => _draft.PageStepRatio = value / 100.0);
        AddNumber(content, Strings.Get("prefs.smoothing"), 10, 300, _draft.ScrollSmoothingMs, "ms",
            value => _draft.ScrollSmoothingMs = value);

        content.Children.Add(Section(Strings.Get("prefs.section.memory")));
        AddNumber(content, Strings.Get("prefs.cache"), 64, 1024, _draft.CacheMegabytes, "MB",
            value => _draft.CacheMegabytes = (int)Math.Round(value));

        content.Children.Add(Section(Strings.Get("prefs.section.appearance")));
        AddNumber(content, Strings.Get("prefs.gap"), 0, 40, _draft.PageGapPixels, "px",
            value => _draft.PageGapPixels = value);
        content.Children.Add(Label(Strings.Get("prefs.background")));
        AddBackgroundPicker(content);

        content.Children.Add(Section(Strings.Get("prefs.section.language")));
        AddLanguagePicker(content);

        content.Children.Add(Section(Strings.Get("prefs.section.startup")));
        AddStartFolderRow(content);

        return root;
    }

    private UIElement BuildButtons()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0),
        };

        var reset = MakeButton(Strings.Get("prefs.reset"));
        reset.Margin = new Thickness(0, 0, 12, 0);
        reset.Click += (_, _) => LoadValues(new AppSettings());
        panel.Children.Add(reset);

        var cancel = MakeButton(Strings.Get("prefs.cancel"));
        cancel.Margin = new Thickness(0, 0, 10, 0);
        cancel.Click += (_, _) =>
        {
            _cancelRequested = true;
            Close();
        };
        panel.Children.Add(cancel);

        var save = MakeButton(Strings.Get("prefs.save"));
        save.IsDefault = true;
        save.Background = Freeze(Color.FromRgb(0x3A, 0x6E, 0xA5));
        save.BorderBrush = Freeze(Color.FromRgb(0x4C, 0x8B, 0xF5));
        save.Click += (_, _) => Save();
        panel.Children.Add(save);

        return panel;
    }

    private void AddNumber(StackPanel host, string label, double min, double max, double value, string suffix, Action<double> apply)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });

        var text = new TextBlock
        {
            Text = label,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Children.Add(text);

        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            Width = 220,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 12, 0),
        };
        Grid.SetColumn(slider, 1);
        row.Children.Add(slider);

        var valueText = new TextBlock
        {
            Text = Describe(Math.Clamp(value, min, max), suffix),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = DimBrush,
        };
        Grid.SetColumn(valueText, 2);
        row.Children.Add(valueText);

        slider.ValueChanged += (_, e) => valueText.Text = Describe(e.NewValue, suffix);

        _numbers.Add((slider, suffix, apply));
        host.Children.Add(row);
    }

    private static string Describe(double value, string suffix) =>
        value.ToString("0", CultureInfo.CurrentCulture) + " " + suffix;

    private void AddBackgroundPicker(StackPanel host)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 14),
        };

        foreach (var (labelKey, tag) in new[]
                 {
                     ("prefs.color.black", "nero"),
                     ("prefs.color.dark", "scuro"),
                     ("prefs.color.gray", "grigio"),
                     ("prefs.color.white", "bianco"),
                     ("prefs.color.sepia", "seppia"),
                 })
        {
            var button = MakeButton(Strings.Get(labelKey));
            button.MinWidth = 0;
            button.Margin = new Thickness(0, 0, 8, 0);

            var selectedTag = tag;
            button.Click += (_, _) =>
            {
                _draft.ReaderBackground = selectedTag;
                UpdateBackgroundButtons();
            };

            _backgroundButtons.Add((button, tag));
            panel.Children.Add(button);
        }

        host.Children.Add(panel);
        UpdateBackgroundButtons();
    }

    private void UpdateBackgroundButtons()
    {
        foreach (var (button, tag) in _backgroundButtons)
        {
            var selected = tag == _draft.ReaderBackground;
            button.Background = selected ? Freeze(Color.FromRgb(0x3A, 0x6E, 0xA5)) : PanelBrush;
            button.BorderBrush = selected ? Freeze(Color.FromRgb(0x4C, 0x8B, 0xF5)) : FrameBrush;
        }
    }

    private void AddLanguagePicker(StackPanel host)
    {
        _languageButton.Width = 260;
        _languageButton.HorizontalAlignment = HorizontalAlignment.Left;
        _languageButton.HorizontalContentAlignment = HorizontalAlignment.Left;
        _languageButton.Padding = new Thickness(10, 6, 10, 6);
        _languageButton.Background = PanelBrush;
        _languageButton.Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        _languageButton.BorderBrush = FrameBrush;
        _languageButton.BorderThickness = new Thickness(1);
        SetLanguageButtonText(NativeName(_draft.Language));
        _languageButton.Click += (_, _) =>
        {
            if (_languagePopup is null) return;
            _languagePopup.IsOpen = !_languagePopup.IsOpen;
        };

        _languageList.Width = 260;
        _languageList.MaxHeight = 280;
        _languageList.ItemsSource = Strings.Languages;
        _languageList.DisplayMemberPath = nameof(LanguageOption.NativeName);
        _languageList.Background = Freeze(Color.FromRgb(0x24, 0x24, 0x24));
        _languageList.Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        _languageList.BorderBrush = FrameBrush;
        _languageList.SelectionChanged += OnLanguageSelected;

        _languagePopup = new Popup
        {
            PlacementTarget = _languageButton,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = new Border
            {
                Background = PanelBrush,
                BorderBrush = FrameBrush,
                BorderThickness = new Thickness(1),
                Child = _languageList,
            },
        };

        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        row.Children.Add(_languageButton);
        host.Children.Add(row);

        host.Children.Add(new TextBlock
        {
            Text = string.Join("  ·  ", Strings.Languages.Select(language => language.NativeName)),
            Foreground = DimBrush,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        });
    }

    private void SelectLanguageOption(string code)
    {
        _languageList.SelectedItem = Strings.Languages.FirstOrDefault(language => language.Code == code)
                                     ?? Strings.Languages[0];

        SetLanguageButtonText(NativeName(_draft.Language));
    }

    private void OnLanguageSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_languageList.SelectedItem is not LanguageOption option) return;

        _draft.Language = option.Code;
        SetLanguageButtonText(option.NativeName);

        if (_languagePopup is not null) _languagePopup.IsOpen = false;
    }

    private void SetLanguageButtonText(string name) => _languageButton.Content = name + "  ▾";

    private static string NativeName(string code) =>
        Strings.Languages.FirstOrDefault(language => language.Code == code)?.NativeName ?? code;

    private void AddStartFolderRow(StackPanel host)
    {
        host.Children.Add(Label(Strings.Get("prefs.startFolder")));

        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var browse = MakeButton(Strings.Get("prefs.browse"));
        browse.Margin = new Thickness(10, 0, 0, 0);
        browse.Click += (_, _) =>
        {
            try
            {
                var picker = new FolderPickerWindow(_startFolder.Text.Trim()) { Owner = this };
                if (picker.ShowDialog() == true && picker.SelectedPath is not null)
                {
                    _startFolder.Text = picker.SelectedPath;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "ManhwaReader", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        DockPanel.SetDock(browse, Dock.Right);
        row.Children.Add(browse);

        _startFolder.Text = _draft.StartFolder ?? string.Empty;
        _startFolder.Padding = new Thickness(8, 5, 8, 5);
        _startFolder.Background = Freeze(Color.FromRgb(0x2A, 0x2A, 0x2A));
        _startFolder.Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        _startFolder.BorderBrush = FrameBrush;
        _startFolder.CaretBrush = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        row.Children.Add(_startFolder);

        host.Children.Add(row);

        host.Children.Add(new TextBlock
        {
            Text = Strings.Get("prefs.startFolder.hint"),
            Foreground = DimBrush,
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
        });

        host.Children.Add(new TextBlock
        {
            Text = Strings.Format("prefs.settingsPath", _draft.LastPath ?? AppSettings.FilePath),
            Foreground = DimBrush,
            FontSize = 10,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 18, 0, 0),
        });
    }

    private void LoadValues(AppSettings settings)
    {
        var values = new[]
        {
            settings.ArrowStepPixels,
            settings.WheelStepPixels,
            settings.PageStepRatio * 100,
            settings.ScrollSmoothingMs,
            settings.CacheMegabytes,
            settings.PageGapPixels,
        };

        for (int i = 0; i < _numbers.Count && i < values.Length; i++)
        {
            _numbers[i].Slider.Value = Math.Clamp(values[i], _numbers[i].Slider.Minimum, _numbers[i].Slider.Maximum);
        }

        _draft.ReaderBackground = settings.ReaderBackground;
        UpdateBackgroundButtons();

        _draft.Language = settings.Language;
        SelectLanguageOption(settings.Language);

        _startFolder.Text = settings.StartFolder ?? string.Empty;
    }

    private void Save()
    {
        ApplyValues();
        Result = _draft;
        DialogResult = true;
    }

    /// <summary>
    /// Chiudere con la X applica le modifiche invece di buttarle: perdere in silenzio
    /// la lingua o la cartella iniziale è peggio di un "annulla" che non annulla.
    /// </summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_cancelRequested && Result is null)
        {
            ApplyValues();
            Result = _draft;
        }

        base.OnClosing(e);
    }

    private void ApplyValues()
    {
        foreach (var (slider, _, apply) in _numbers) apply(slider.Value);

        var folder = _startFolder.Text.Trim();
        _draft.StartFolder = string.IsNullOrWhiteSpace(folder) ? null : folder;
    }

    private static TextBlock Section(string title) => new()
    {
        Text = title,
        FontSize = 11,
        Foreground = DimBrush,
        Margin = new Thickness(0, 14, 0, 10),
    };

    private static TextBlock Label(string title) => new()
    {
        Text = title,
        Margin = new Thickness(0, 0, 0, 8),
    };

    private static Button MakeButton(string text) => new()
    {
        Content = text,
        Padding = new Thickness(16, 7, 16, 7),
        Background = PanelBrush,
        Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6)),
        BorderBrush = FrameBrush,
        BorderThickness = new Thickness(1),
        MinWidth = 90,
    };

    private static Brush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
