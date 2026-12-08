using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ManhwaReader.App.Localization;

namespace ManhwaReader.App;

/// <summary>Dialog "Informazioni": crediti dell'applicazione e dell'icona, con la versione.</summary>
public sealed class AboutWindow : Window
{
    private static readonly Brush PanelBrush = Freeze(Color.FromRgb(0x24, 0x24, 0x24));
    private static readonly Brush FrameBrush = Freeze(Color.FromRgb(0x3A, 0x3A, 0x3A));
    private static readonly Brush DimBrush = Freeze(Color.FromRgb(0x9A, 0x9A, 0x9A));
    private static readonly Brush LinkBrush = Freeze(Color.FromRgb(0x7F, 0xB2, 0xFF));

    public AboutWindow()
    {
        Title = Strings.Get("about.title");
        Icon = AppIcon.Window;
        FlowDirection = Strings.FlowDirection;
        Width = 460;
        Height = 356;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = Freeze(Color.FromRgb(0x1B, 0x1B, 0x1B));
        Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6));
        FontSize = 13;

        Content = BuildContent();
    }

    /// <summary>Versione dell'assembly dell'app (es. "1.0.2").</summary>
    public static string Version
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "1.0.0" : version.ToString(3);
        }
    }

    private FrameworkElement BuildContent()
    {
        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var image = new Image
        {
            Source = AppIcon.Window,
            Width = 72,
            Height = 72,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 0, 14),
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        stack.Children.Add(image);

        var tagline = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            FontSize = 15,
            MaxWidth = 380,
        };
        tagline.Inlines.Add(new Bold(new Run("ManhwaReader")));
        tagline.Inlines.Add(new Run(", a simple webtoon reader by Massimo Soricetti"));
        stack.Children.Add(tagline);

        stack.Children.Add(new TextBlock
        {
            Text = Strings.Format("about.version", Version),
            Foreground = DimBrush,
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0),
        });

        stack.Children.Add(new Border
        {
            Height = 1,
            Width = 260,
            Background = FrameBrush,
            Margin = new Thickness(0, 18, 0, 16),
        });

        var credits = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            FontSize = 12,
            Foreground = DimBrush,
        };
        credits.Inlines.Add(new Run("Icon art by "));

        var link = new Hyperlink(new Run("Magnific"))
        {
            NavigateUri = new Uri("https://www.flaticon.com/authors/magnific"),
            Foreground = LinkBrush,
            ToolTip = "https://www.flaticon.com/authors/magnific",
        };
        link.RequestNavigate += (_, args) => OpenLink(args.Uri);
        credits.Inlines.Add(link);

        stack.Children.Add(credits);

        var address = new TextBlock
        {
            FontSize = 11,
            Foreground = DimBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 3, 0, 0),
        };
        var addressLink = new Hyperlink(new Run("https://www.flaticon.com/authors/magnific"))
        {
            NavigateUri = new Uri("https://www.flaticon.com/authors/magnific"),
            Foreground = DimBrush,
        };
        addressLink.RequestNavigate += (_, args) => OpenLink(args.Uri);
        address.Inlines.Add(addressLink);
        stack.Children.Add(address);

        var close = new Button
        {
            Content = Strings.Get("about.close"),
            Padding = new Thickness(18, 7, 18, 7),
            Margin = new Thickness(0, 24, 0, 0),
            MinWidth = 96,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = PanelBrush,
            Foreground = Freeze(Color.FromRgb(0xE6, 0xE6, 0xE6)),
            BorderBrush = FrameBrush,
            BorderThickness = new Thickness(1),
            IsCancel = true,
        };
        close.Click += (_, _) => Close();
        stack.Children.Add(close);

        return new Border
        {
            Background = Freeze(Color.FromRgb(0x1B, 0x1B, 0x1B)),
            Padding = new Thickness(28, 26, 28, 24),
            Child = stack,
        };
    }

    private static void OpenLink(Uri uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Diag.Log("apertura link non riuscita: " + ex.Message);
        }
    }

    private static Brush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
