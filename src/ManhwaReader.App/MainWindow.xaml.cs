using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ManhwaReader.App.Controls;
using ManhwaReader.App.Localization;
using ManhwaReader.App.Settings;
using ManhwaReader.Core;
using ManhwaReader.Core.Comics;
using ManhwaReader.Core.Imaging;

namespace ManhwaReader.App;

public partial class MainWindow : Window
{
    private static readonly Brush ActiveBorder = Freeze(Color.FromRgb(0x4C, 0x8B, 0xF5));
    private static readonly Brush InactiveBorder = Freeze(Color.FromRgb(0x1E, 0x1E, 0x1E));

    private readonly string? _startupPath;

    private CancellationTokenSource? _loadCts;
    private IComicChapter? _chapter;
    private AppSettings _settings = new();
    private Pane _active = Pane.Left;
    private bool _fullscreen;
    private bool _initialised;
    private bool _loading;

    private enum Pane
    {
        Left,
        Right,
    }

    public MainWindow()
        : this(null)
    {
    }

    public MainWindow(string? startupPath)
    {
        Diag.Log("MainWindow ctor begin");

        _settings = AppSettings.Load();
        Strings.SetLanguage(_settings.Language);

        InitializeComponent();
        Icon = AppIcon.Window;
        Diag.Log("InitializeComponent done");

        _startupPath = startupPath ?? Environment.GetCommandLineArgs()
            .Skip(1)
            .FirstOrDefault(arg => !arg.StartsWith("--"));

        Browser.PaneActivated += (_, _) => SetActivePane(Pane.Left);
        Viewer.PaneActivated += (_, _) => SetActivePane(Pane.Right);
        Viewer.VisiblePageChanged += (_, e) => Browser.SetPageInfo(e.Page, e.Total);
        Browser.ChapterRequested += (_, path) => OpenChapterAsync(path);
        Browser.PreferencesRequested += (_, _) => OpenPreferences();
        Browser.AboutRequested += (_, _) => OpenAbout();
        Browser.PageJumpRequested += (_, page) =>
        {
            Viewer.JumpToPage(page);
            SetActivePane(Pane.Right);
        };

        Splitter.DragStarted += (_, _) => Viewer.BeginInteractiveResize();
        Splitter.DragCompleted += (_, _) => Viewer.EndInteractiveResize();

        Loaded += (_, _) => Initialise();
    }

    /// <summary>Vero quando un capitolo è stato aperto e le sue tavole sono in memoria.</summary>
    public bool IsChapterReady => _chapter is not null;

    /// <summary>Vero mentre un capitolo è in apertura.</summary>
    public bool IsLoadingChapter => _loading;

    /// <summary>Prepara la finestra senza mostrarla (modalità --render).</summary>
    public void InitialiseForRender() => Initialise();

    /// <summary>Regolazioni usate solo dalla modalità --render: larghezza del pannello e posizione di lettura.</summary>
    public void ApplyRenderOptions(double splitWidth, double scrollPixels)
    {
        if (splitWidth > 120) LeftColumn.Width = new GridLength(splitWidth);
        if (scrollPixels > 0) Viewer.SetOffsetImmediate(scrollPixels);
    }

    /// <summary>Salto pagina usato dalla modalità --render (senza animazione).</summary>
    public void JumpToPageForRender(int page) => Viewer.JumpToPageImmediate(page);

    private void Initialise()
    {
        if (_initialised) return;
        _initialised = true;

        ApplySettings();
        ApplyLanguage();
        OpenStartupPath();
        SetActivePane(Pane.Left);
    }

    /// <summary>Applica (o riapplica) la lingua corrente a tutta l'interfaccia.</summary>
    private void ApplyLanguage()
    {
        Strings.SetLanguage(_settings.Language);
        FlowDirection = Strings.FlowDirection;

        Browser.ApplyLanguage();
        Viewer.ApplyLanguage();

        UpdateTitle();
    }

    private void UpdateTitle()
    {
        Title = _chapter is null
            ? "ManhwaReader"
            : Strings.Format("window.title", _chapter.Title, _chapter.Pages.Count);
    }

    private void ApplySettings()
    {
        LeftColumn.Width = new GridLength(Math.Clamp(_settings.LeftPanelWidth, 220, 900));

        Viewer.ApplySettings(_settings.ArrowStepPixels, _settings.WheelStepPixels,
            _settings.PageStepRatio, _settings.ScrollSmoothingMs, _settings.CacheMegabytes,
            _settings.PageGapPixels);
        Viewer.SetBackground(_settings.BackgroundColor);
    }

    private void OpenAbout()
    {
        var dialog = new AboutWindow { Owner = this };
        dialog.ShowDialog();
    }

    private void OpenPreferences()
    {
        // La larghezza del pannello si regola trascinando: quella corrente è il valore da salvare.
        if (LeftColumn.ActualWidth > 200) _settings.LeftPanelWidth = LeftColumn.ActualWidth;

        var dialog = new PreferencesWindow(_settings.Clone()) { Owner = this };
        dialog.ShowDialog();

        // Result è valorizzato anche quando il dialog viene chiuso con la X (che applica).
        if (dialog.Result is null) return;

        _settings = dialog.Result;
        var error = _settings.Save();
        if (error is not null)
        {
            MessageBox.Show(this, Strings.Format("error.settingsSave", error),
                "ManhwaReader", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        ApplySettings();
        ApplyLanguage();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (LeftColumn.ActualWidth > 200)
        {
            _settings.LeftPanelWidth = LeftColumn.ActualWidth;
            _settings.Save();
        }

        base.OnClosing(e);
    }
    /// <summary>Accetta un percorso sulla riga di comando ("Apri con", collegamenti, test).</summary>
    private void OpenStartupPath()
    {
        Diag.Log($"startup: cli='{_startupPath}' start='{_settings.StartFolder}' " +
                 $"exists={Directory.Exists(_settings.StartFolder ?? string.Empty)}");

        if (!string.IsNullOrWhiteSpace(_startupPath) && File.Exists(_startupPath))
        {
            var directory = Path.GetDirectoryName(_startupPath);
            Browser.Navigate(string.IsNullOrEmpty(directory) ? null : directory);
            Browser.SelectPath(_startupPath);
            OpenChapterAsync(_startupPath);
            return;
        }

        if (!string.IsNullOrWhiteSpace(_startupPath) && Directory.Exists(_startupPath))
        {
            Browser.Navigate(_startupPath);
            return;
        }

        if (!string.IsNullOrWhiteSpace(_settings.StartFolder) && Directory.Exists(_settings.StartFolder))
        {
            Browser.Navigate(_settings.StartFolder);
            return;
        }

        Browser.LoadInitial();
    }

    private async void OpenChapterAsync(string path)
    {
        _loadCts?.Cancel();
        var cts = new CancellationTokenSource();
        _loadCts = cts;
        _loading = true;

        Viewer.ShowMessage("viewer.opening", Path.GetFileName(path));
        Browser.SetPageInfo(0, 0);
        DisposeChapter();

        try
        {
            var progress = new Progress<(int Done, int Total)>(p =>
                Viewer.ShowMessage("viewer.progress", p.Done, p.Total));

            var (chapter, sizes) = await Task.Run(() =>
            {
                var opened = ChapterFactory.Open(path, cts.Token);
                try
                {
                    return (opened, ChapterProbe.ReadSizes(opened, cts.Token, progress));
                }
                catch
                {
                    opened.Dispose();
                    throw;
                }
            }, cts.Token);

            if (cts.IsCancellationRequested)
            {
                chapter.Dispose();
                return;
            }

            _chapter = chapter;
            Viewer.SetChapter(chapter, sizes);
            Browser.SetPageInfo(0, chapter.Pages.Count);
            UpdateTitle();
        }
        catch (OperationCanceledException)
        {
            // apertura superata da un'altra selezione
        }
        catch (ComicException ex)
        {
            Viewer.ShowError(ex.Key, ex.Arguments);
            Browser.SetPageInfo(0, 0);
            Title = "ManhwaReader";
        }
        catch (Exception ex)
        {
            Viewer.ShowRawError(ex.Message);
            Browser.SetPageInfo(0, 0);
            Title = "ManhwaReader";
        }
        finally
        {
            if (ReferenceEquals(_loadCts, cts)) _loading = false;
        }
    }

    private void DisposeChapter()
    {
        _chapter?.Dispose();
        _chapter = null;
    }

    private bool IsControlDown => (Keyboard.Modifiers & ModifierKeys.Control) != 0;

    private void SetActivePane(Pane pane)
    {
        _active = pane;
        LeftPaneBorder.BorderBrush = pane == Pane.Left ? ActiveBorder : InactiveBorder;
        RightPaneBorder.BorderBrush = pane == Pane.Right ? ActiveBorder : InactiveBorder;

        // Non rubare il focus se è già dentro il pannello: altrimenti cliccare la casella
        // "vai a tavola" sposterebbe il cursore sulla lista.
        if (pane == Pane.Left)
        {
            if (!Browser.IsKeyboardFocusWithin) Browser.FocusList();
        }
        else
        {
            if (!Viewer.IsKeyboardFocusWithin) Viewer.Focus();
        }
    }

    private void ToggleFullscreen()
    {
        if (!_fullscreen)
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            if (WindowState == WindowState.Normal) WindowState = WindowState.Maximized;
            _fullscreen = true;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = WindowState.Maximized;
            _fullscreen = false;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.OemComma when IsControlDown:
                OpenPreferences();
                e.Handled = true;
                break;

            case Key.F1:
                OpenAbout();
                e.Handled = true;
                break;

            case Key.F11:
                ToggleFullscreen();
                e.Handled = true;
                break;

            case Key.Escape when _fullscreen:
                ToggleFullscreen();
                e.Handled = true;
                break;

            case Key.Tab:
                SetActivePane(_active == Pane.Left ? Pane.Right : Pane.Left);
                e.Handled = true;
                break;
        }
    }

    private static Brush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
