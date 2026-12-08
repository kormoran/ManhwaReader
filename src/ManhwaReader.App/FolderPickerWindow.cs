using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ManhwaReader.App.Localization;
using ManhwaReader.Core.Text;

namespace ManhwaReader.App;

/// <summary>
/// Selettore di cartelle scritto in WPF. Il dialog nativo (IFileOpenDialog) va in
/// fail-fast (0xc0000409 in ucrtbase) su alcune configurazioni: questo non usa codice nativo.
/// </summary>
public sealed class FolderPickerWindow : Window
{
    private static readonly Brush PanelBrush = Freeze(Color.FromRgb(0x24, 0x24, 0x24));
    private static readonly Brush FrameBrush = Freeze(Color.FromRgb(0x3A, 0x3A, 0x3A));
    private static readonly Brush DimBrush = Freeze(Color.FromRgb(0x9A, 0x9A, 0x9A));

    private readonly ListBox _list = new();
    private readonly TextBlock _pathText = new();
    private readonly ObservableCollection<FolderEntry> _items = new();

    private string? _current;

    public FolderPickerWindow(string? startDirectory)
    {
        Title = Strings.Get("picker.title");
        Icon = AppIcon.Window;
        FlowDirection = Strings.FlowDirection;
        Width = 600;
        Height = 540;
        MinWidth = 420;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = Freeze(Color.FromRgb(0x1B, 0x1B, 0x1B));
        Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        FontSize = 13;

        Content = BuildContent();

        var start = !string.IsNullOrWhiteSpace(startDirectory) && Directory.Exists(startDirectory)
            ? startDirectory
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Load(start);
    }

    /// <summary>Cartella scelta, null se l'utente ha annullato.</summary>
    public string? SelectedPath { get; private set; }

    private UIElement BuildContent()
    {
        var root = new DockPanel { Margin = new Thickness(16) };

        var buttons = BuildButtons();
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(header, Dock.Top);
        var up = new Button
        {
            Content = "↑",
            Width = 30,
            Height = 24,
            Margin = new Thickness(8, 0, 0, 0),
            Background = PanelBrush,
            Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6)),
            BorderBrush = FrameBrush,
            ToolTip = Strings.Get("browser.tip.up"),
        };
        up.Click += (_, _) => GoUp();

        DockPanel.SetDock(up, Dock.Right);
        header.Children.Add(up);

        _pathText.Foreground = Freeze(Color.FromRgb(0xCF, 0xCF, 0xCF));
        _pathText.FontSize = 12;
        _pathText.TextTrimming = TextTrimming.CharacterEllipsis;
        _pathText.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(_pathText);

        root.Children.Add(header);

        _list.Background = Freeze(Color.FromRgb(0x16, 0x16, 0x16));
        _list.BorderBrush = FrameBrush;
        _list.BorderThickness = new Thickness(1);
        _list.Foreground = Freeze(Color.FromRgb(0xE0, 0xE0, 0xE0));
        _list.ItemsSource = _items;

        var itemStyle = new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        _list.ItemContainerStyle = itemStyle;
        _list.MouseDoubleClick += (_, _) => OpenSelected();
        _list.KeyDown += List_KeyDown;

        root.Children.Add(_list);

        return root;
    }

    private UIElement BuildButtons()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0),
        };

        var cancel = MakeButton(Strings.Get("prefs.cancel"));
        cancel.Margin = new Thickness(0, 0, 10, 0);
        cancel.Click += (_, _) => Close();
        panel.Children.Add(cancel);

        var choose = MakeButton(Strings.Get("picker.choose"));
        choose.IsDefault = true;
        choose.MinWidth = 200;
        choose.Background = Freeze(Color.FromRgb(0x3A, 0x6E, 0xA5));
        choose.BorderBrush = Freeze(Color.FromRgb(0x4C, 0x8B, 0xF5));
        choose.Click += (_, _) => Choose();
        panel.Children.Add(choose);

        return panel;
    }

    private void Choose()
    {
        SelectedPath = ResolveSelection();
        DialogResult = true;
    }

    /// <summary>
    /// Vince la cartella evidenziata nell'elenco; se non c'è selezione (o è "..") si usa la
    /// cartella in cui ci si trova. Prima si restituiva sempre la cartella corrente, quindi
    /// selezionare una sottocartella e premere il pulsante salvava quella sbagliata.
    /// </summary>
    public string? ResolveSelection()
    {
        if (_list.SelectedItem is not FolderEntry entry) return _current;
        if (entry.IsParent) return string.IsNullOrEmpty(entry.Path) ? _current : entry.Path;
        return entry.Path;
    }

    private void Load(string? path)
    {
        _current = path;
        _pathText.Text = path ?? Strings.Get("browser.thisPc");
        _pathText.ToolTip = path;
        _items.Clear();

        if (path is not null)
        {
            var parent = Directory.GetParent(path)?.FullName;
            _items.Add(new FolderEntry("..", parent ?? string.Empty, IsParent: true));
        }

        try
        {
            if (path is null)
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!drive.IsReady) continue;
                        _items.Add(new FolderEntry(drive.Name.TrimEnd(Path.DirectorySeparatorChar), drive.RootDirectory.FullName));
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
            else if (Directory.Exists(path))
            {
                var directories = new List<string>();

                try
                {
                    directories.AddRange(Directory.EnumerateDirectories(path));
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
                }

                directories.Sort((a, b) => NaturalComparer.Instance.Compare(Path.GetFileName(a), Path.GetFileName(b)));

                foreach (var directory in directories)
                {
                    var info = new DirectoryInfo(directory);
                    if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    _items.Add(new FolderEntry(info.Name, info.FullName));
                }
            }
        }
        catch (Exception ex)
        {
            Diag.Log("folder picker: " + ex.Message);
        }

        // Nessuna selezione iniziale: così "Seleziona" senza toccare nulla prende la cartella corrente.
        _list.SelectedIndex = -1;
    }

    private void GoUp()
    {
        if (_current is null) return;

        var parent = Directory.GetParent(_current)?.FullName;
        Load(parent);
    }

    private void OpenSelected()
    {
        if (_list.SelectedItem is not FolderEntry entry) return;

        if (entry.Path.Length == 0)
        {
            Load(null);
            return;
        }

        Load(entry.Path);
    }

    private void List_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                OpenSelected();
                e.Handled = true;
                break;

            case Key.Back:
                GoUp();
                e.Handled = true;
                break;
        }
    }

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

    private sealed record FolderEntry(string Name, string Path, bool IsParent = false)
    {
        public override string ToString() => Name;
    }
}
