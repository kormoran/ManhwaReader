using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ManhwaReader.App.Localization;
using ManhwaReader.Core.Comics;
using ManhwaReader.Core.Text;

namespace ManhwaReader.App.Controls;

/// <summary>Esplora il disco: cartelle, unità e archivi. Non è un file manager completo, solo navigazione.</summary>
public partial class FileBrowserView : UserControl
{
    private readonly ObservableCollection<BrowserItem> _items = new();
    private readonly DispatcherTimer _openTimer;

    private string? _current;
    private BrowserItem? _pending;

    private bool _suppressSelection;

    private int _folders;
    private int _archives;
    private int _images;
    private int _page;
    private int _total;

    public FileBrowserView()
    {
        InitializeComponent();

        List.ItemsSource = _items;

        _openTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _openTimer.Tick += (_, _) =>
        {
            _openTimer.Stop();
            OpenPending();
        };

        PreviewMouseDown += (_, _) => PaneActivated?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler<string>? ChapterRequested;

    public event EventHandler? PaneActivated;

    public event EventHandler? PreferencesRequested;

    public event EventHandler? AboutRequested;

    /// <summary>Chiede di saltare a una tavola (numero a partire da 1).</summary>
    public event EventHandler<int>? PageJumpRequested;

    /// <summary>Riapplica i testi tradotti (lingua cambiata o primo avvio).</summary>
    public void ApplyLanguage()
    {
        UpButton.ToolTip = Strings.Get("browser.tip.up");
        PreferencesButton.ToolTip = Strings.Get("browser.tip.prefs");
        AboutButton.ToolTip = Strings.Get("browser.tip.about");
        GotoBox.ToolTip = Strings.Get("browser.tip.goto");
        PathText.Text = _current ?? Strings.Get("browser.thisPc");

        UpdateStatusText();
        UpdatePageText();
    }

    /// <summary>Indicatore "Tavola X / Y". Zero significa "nessun capitolo aperto".</summary>
    public void SetPageInfo(int page, int total)
    {
        _page = page;
        _total = total;
        UpdatePageText();
    }

    private void UpdatePageText()
    {
        PageText.Text = _total <= 0
            ? string.Empty
            : _page <= 0
                ? Strings.Format("browser.status.pages", _total)
                : Strings.Format("browser.page.indicator", _page, _total);

        GotoBox.Visibility = _total > 0 ? Visibility.Visible : Visibility.Collapsed;

        // Mentre si digita il numero la casella non viene sovrascritta dallo scorrimento.
        if (!GotoBox.IsKeyboardFocusWithin)
        {
            GotoBox.Text = _page > 0 ? _page.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }
    }

    private void UpdateStatusText()
    {
        if (_current is null)
        {
            StatusText.Text = Strings.Format("browser.status.units", _items.Count);
            return;
        }

        var parts = new List<string>
        {
            Strings.Format("browser.status.folders", _folders),
            Strings.Format("browser.status.archives", _archives),
        };

        if (_images > 0) parts.Add(Strings.Format("browser.status.pages", _images));

        StatusText.Text = string.Join(" · ", parts);
    }

    public void LoadInitial()
    {
        Navigate(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    public void FocusList() => List.Focus();

    /// <summary>Evidenzia un elemento dell'elenco corrente senza riaprirlo.</summary>
    public void SelectPath(string path)
    {
        var match = _items.FirstOrDefault(item =>
            string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase));

        if (match is null) return;

        _suppressSelection = true;
        List.SelectedItem = match;
        List.ScrollIntoView(match);
        _suppressSelection = false;
    }

    public void Navigate(string? path)
    {
        Diag.Log($"browser.navigate '{path}'");
        _openTimer.Stop();
        _current = path;
        UpButton.IsEnabled = path is not null;
        PathText.Text = path ?? Strings.Get("browser.thisPc");

        _items.Clear();

        if (path is null)
        {
            LoadDrives();
            return;
        }

        if (!Directory.Exists(path))
        {
            StatusText.Text = Strings.Get("browser.status.denied");
            return;
        }

        var parent = Directory.GetParent(path)?.FullName;
        _items.Add(new BrowserItem
        {
            Kind = BrowserItemKind.Parent,
            Name = "..",
            Path = parent ?? string.Empty,
            Detail = parent ?? Strings.Get("browser.thisPc"),
            Glyph = "↰",
        });

        int folders = 0;
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(path))
            {
                var info = new DirectoryInfo(directory);
                if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;

                _items.Add(new BrowserItem
                {
                    Kind = BrowserItemKind.Directory,
                    Name = info.Name,
                    Path = info.FullName,
                    Glyph = "▸",
                });
                folders++;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // cartella parzialmente accessibile: mostro quello che si può leggere
        }
        catch (IOException)
        {
        }

        int archives = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(path))
            {
                if (!ChapterFactory.IsArchive(file)) continue;

                var info = new FileInfo(file);
                if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;

                _items.Add(new BrowserItem
                {
                    Kind = BrowserItemKind.Archive,
                    Name = info.Name,
                    Path = info.FullName,
                    Detail = FormatSize(info.Length),
                    Glyph = "▒",
                });
                archives++;
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }

        SortItems();

        _folders = folders;
        _archives = archives;
        _images = CountImages(path);
        UpdateStatusText();

        SelectFirst();

        if (_images > 0 && _current is not null)
        {
            ChapterRequested?.Invoke(this, path);
        }
    }

    private void LoadDrives()
    {
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady) continue;

                _items.Add(new BrowserItem
                {
                    Kind = BrowserItemKind.Drive,
                    Name = drive.Name.TrimEnd(Path.DirectorySeparatorChar),
                    Path = drive.RootDirectory.FullName,
                    Detail = drive.VolumeLabel,
                    Glyph = "▣",
                });
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        SortItems();
        UpdateStatusText();
        SelectFirst();
    }

    private void SortItems()
    {
        var ordered = _items
            .OrderBy(item => item.Kind switch
            {
                BrowserItemKind.Parent => 0,
                BrowserItemKind.Drive => 1,
                BrowserItemKind.Directory => 2,
                _ => 3,
            })
            .ThenBy(item => item.Name, NaturalComparer.Instance)
            .ToList();

        _items.Clear();
        foreach (var item in ordered) _items.Add(item);
    }

    private void SelectFirst()
    {
        if (_items.Count > 0) List.SelectedIndex = 0;
    }

    private void GoUp()
    {
        if (_current is null) return;
        var parent = Directory.GetParent(_current)?.FullName;
        Navigate(parent);
    }

    private static int CountImages(string directory)
    {
        var count = 0;

        try
        {
            foreach (var file in Directory.EnumerateFiles(directory))
            {
                if (ImageFiles.IsImage(file) && !ImageFiles.IsJunk(Path.GetFileName(file))) count++;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return count;
    }

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        int unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? $"{bytes} {units[unit]}"
            : value.ToString("0.#", CultureInfo.CurrentCulture) + " " + units[unit];
    }

    private void OpenPending()
    {
        if (_pending is { Kind: BrowserItemKind.Archive } archive)
        {
            ChapterRequested?.Invoke(this, archive.Path);
        }
    }

    private void Activate(BrowserItem? item)
    {
        if (item is null) return;

        switch (item.Kind)
        {
            case BrowserItemKind.Parent:
                Navigate(string.IsNullOrEmpty(item.Path) ? null : item.Path);
                break;

            case BrowserItemKind.Drive:
            case BrowserItemKind.Directory:
                Navigate(item.Path);
                break;

            case BrowserItemKind.Archive:
                _openTimer.Stop();
                ChapterRequested?.Invoke(this, item.Path);
                break;
        }
    }


    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection) return;

        _pending = List.SelectedItem as BrowserItem;
        _openTimer.Stop();

        if (_pending is { Kind: BrowserItemKind.Archive })
        {
            _openTimer.Start();
        }
    }

    private void List_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Activate(List.SelectedItem as BrowserItem);
    }

    private void List_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                Activate(List.SelectedItem as BrowserItem);
                e.Handled = true;
                break;

            case Key.Back:
                GoUp();
                e.Handled = true;
                break;
        }
    }

    private void UpButton_Click(object sender, RoutedEventArgs e) => GoUp();

    private void PreferencesButton_Click(object sender, RoutedEventArgs e) =>
        PreferencesRequested?.Invoke(this, EventArgs.Empty);

    private void AboutButton_Click(object sender, RoutedEventArgs e) =>
        AboutRequested?.Invoke(this, EventArgs.Empty);

    private void GotoBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        foreach (var character in e.Text)
        {
            if (char.IsDigit(character)) continue;
            e.Handled = true;
            return;
        }
    }

    private void GotoBox_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                if (int.TryParse(GotoBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var page) && page > 0)
                {
                    PageJumpRequested?.Invoke(this, page);
                }

                e.Handled = true;
                break;

            case Key.Escape:
                GotoBox.Text = _page > 0 ? _page.ToString(CultureInfo.InvariantCulture) : string.Empty;
                List.Focus();
                e.Handled = true;
                break;
        }
    }

    private void GotoBox_LostFocus(object sender, RoutedEventArgs e)
    {
        GotoBox.Text = _page > 0 ? _page.ToString(CultureInfo.InvariantCulture) : string.Empty;
    }
}
