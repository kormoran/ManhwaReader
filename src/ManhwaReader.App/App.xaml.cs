using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ManhwaReader.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Diag.Log("OnStartup args=" + string.Join(" | ", e.Args));
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // Diagnostica: "ManhwaReader --check-strings <file>" verifica le traduzioni mancanti.
        var checkIndex = Array.IndexOf(e.Args, "--check-strings");
        if (checkIndex >= 0 && checkIndex + 1 < e.Args.Length)
        {
            var issues = Localization.Strings.Validate();
            File.WriteAllLines(e.Args[checkIndex + 1],
                issues.Count == 0 ? new[] { "OK" } : issues);

            // Shutdown() qui non basta: la finestra non esiste ancora e il dispatcher non è
            // partito, quindi il processo resterebbe vivo senza interfaccia. Uscita diretta.
            Environment.Exit(issues.Count == 0 ? 0 : 1);
            return;
        }

        // Diagnostica: "ManhwaReader --render-prefs <png>" disegna il dialog delle preferenze.
        var prefsIndex = Array.IndexOf(e.Args, "--render-prefs");
        if (prefsIndex >= 0 && prefsIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = RenderPreferencesAsync(e.Args[prefsIndex + 1]);
            base.OnStartup(e);
            return;
        }

        // Diagnostica: "ManhwaReader --render-about <png>" disegna il dialog Informazioni.
        var aboutIndex = Array.IndexOf(e.Args, "--render-about");
        if (aboutIndex >= 0 && aboutIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = RenderAboutAsync(e.Args[aboutIndex + 1]);
            base.OnStartup(e);
            return;
        }

        // Diagnostica: "ManhwaReader --render-picker <png> [cartella]" disegna il selettore cartelle.
        var pickerIndex = Array.IndexOf(e.Args, "--render-picker");
        if (pickerIndex >= 0 && pickerIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var start = e.Args.Length > pickerIndex + 2 ? e.Args[pickerIndex + 2] : null;
            _ = RenderPickerAsync(e.Args[pickerIndex + 1], start);
            base.OnStartup(e);
            return;
        }

        // Diagnostica: "ManhwaReader --stress <percorso>" scorre il capitolo in lungo e in largo
        // e controlla che la cache resti entro il budget (usato per validare l'eviction).
        var stressIndex = Array.IndexOf(e.Args, "--stress");
        if (stressIndex >= 0 && stressIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            _ = RunStressAsync(new MainWindow(e.Args[stressIndex + 1]));
            base.OnStartup(e);
            return;
        }

        // Modalità diagnostica: "ManhwaReader --render <png> [<percorso>] [--split N] [--scroll N]"
        // Dispone la finestra fuori schermo, salva un PNG e chiude.
        var renderIndex = Array.IndexOf(e.Args, "--render");
        if (renderIndex >= 0 && renderIndex + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var target = e.Args[renderIndex + 1];
            string? source = null;
            double split = 0;
            double scroll = 0;
            int page = 0;

            for (var i = renderIndex + 2; i < e.Args.Length; i++)
            {
                switch (e.Args[i])
                {
                    case "--split" when i + 1 < e.Args.Length:
                        double.TryParse(e.Args[++i], out split);
                        break;

                    case "--scroll" when i + 1 < e.Args.Length:
                        double.TryParse(e.Args[++i], out scroll);
                        break;

                    case "--page" when i + 1 < e.Args.Length:
                        int.TryParse(e.Args[++i], out page);
                        break;

                    default:
                        source ??= e.Args[i];
                        break;
                }
            }

            try
            {
                var window = new MainWindow(source);
                Diag.Log("MainWindow created");
                _ = RenderSnapshotAsync(window, target, split, scroll, page);
            }
            catch (Exception ex)
            {
                Diag.Log("creazione finestra NON riuscita: " + ex);
                File.WriteAllText(target + ".error.txt", ex.ToString());
                Shutdown();
                return;
            }

            base.OnStartup(e);
            return;
        }

        base.OnStartup(e);

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }

    private async Task RenderPreferencesAsync(string target)
    {
        try
        {
            var settings = Settings.AppSettings.Load();
            Localization.Strings.SetLanguage(settings.Language);
            var window = new PreferencesWindow(settings);
            if (window.Content is not FrameworkElement content)
            {
                File.WriteAllText(target + ".error.txt", "Contenuto non disponibile.");
                Shutdown();
                return;
            }

            window.Content = null;
            window.ApplyInitialState();

            // Il contenuto mantiene il suo margine: per un'anteprima fedele lo si dispone
            // dentro un contenitore che applica margine e sfondo come farebbe la finestra.
            content.Margin = new Thickness(0);
            var host = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1B)),
                Padding = new Thickness(24, 20, 24, 18),
                Child = content,
            };

            var size = new Size(700, 760);
            var bounds = new Rect(size);

            for (var pass = 0; pass < 3; pass++)
            {
                host.Measure(size);
                host.Arrange(bounds);
                host.UpdateLayout();
                await Task.Delay(80);
            }

            SavePng(host, target, size);
        }
        catch (Exception ex)
        {
            File.WriteAllText(target + ".error.txt", ex.ToString());
        }

        Shutdown();
    }

    private async Task RenderAboutAsync(string target)
    {
        try
        {
            var settings = Settings.AppSettings.Load();
            Localization.Strings.SetLanguage(settings.Language);

            var window = new AboutWindow();
            if (window.Content is not FrameworkElement content)
            {
                File.WriteAllText(target + ".error.txt", "Contenuto non disponibile.");
                Shutdown();
                return;
            }

            window.Content = null;

            var size = new Size(460, 372);
            var bounds = new Rect(size);

            for (var pass = 0; pass < 3; pass++)
            {
                content.Measure(size);
                content.Arrange(bounds);
                content.UpdateLayout();
                await Task.Delay(80);
            }

            SavePng(content, target, size);
        }
        catch (Exception ex)
        {
            File.WriteAllText(target + ".error.txt", ex.ToString());
        }

        Shutdown();
    }

    private async Task RenderPickerAsync(string target, string? start)
    {
        try
        {
            var window = new FolderPickerWindow(start);
            if (window.Content is not FrameworkElement content)
            {
                File.WriteAllText(target + ".error.txt", "Contenuto non disponibile.");
                Shutdown();
                return;
            }

            window.Content = null;

            content.Margin = new Thickness(0);
            var host = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1B)),
                Padding = new Thickness(16),
                Child = content,
            };

            var size = new Size(600, 540);
            var bounds = new Rect(size);

            for (var pass = 0; pass < 3; pass++)
            {
                host.Measure(size);
                host.Arrange(bounds);
                host.UpdateLayout();
                await Task.Delay(80);
            }

            SavePng(host, target, size);
        }
        catch (Exception ex)
        {
            File.WriteAllText(target + ".error.txt", ex.ToString());
        }

        Shutdown();
    }

    private async Task RenderSnapshotAsync(MainWindow window, string target, double split, double scroll, int page)
    {
        if (window.Content is not FrameworkElement content)
        {
            File.WriteAllText(target + ".error.txt", "Contenuto della finestra non disponibile.");
            Shutdown();
            return;
        }

        // La finestra non viene mostrata: il contenuto viene disposto e disegnato fuori schermo.
        window.Content = null;
        Diag.Log("content detached");
        window.InitialiseForRender();
        Diag.Log("window initialised");

        window.ApplyRenderOptions(split, 0);

        var size = new Size(1600, 1000);
        var bounds = new Rect(size);

        // Attende che il capitolo sia aperto (archivi grandi richiedono tempo), poi disegna.
        var wait = System.Diagnostics.Stopwatch.StartNew();
        while (!window.IsChapterReady && window.IsLoadingChapter && wait.Elapsed < TimeSpan.FromMinutes(3))
        {
            content.Measure(size);
            content.Arrange(bounds);
            await Task.Delay(100);
        }

        Diag.Log($"chapter ready={window.IsChapterReady} after {wait.ElapsedMilliseconds} ms");

        if (page > 0) window.JumpToPageForRender(page);

        try
        {
            // Più passate: la prima richiede le tavole, le successive le disegnano quando sono pronte.
            for (var pass = 0; pass < 40; pass++)
            {
                content.Measure(size);
                content.Arrange(bounds);
                content.UpdateLayout();

                if (pass == 1) window.ApplyRenderOptions(0, scroll);

                if (pass == 39) SavePng(content, target, size);
                await Task.Delay(60);
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(target + ".error.txt", ex.ToString());
        }

        Shutdown();
    }

    /// <summary>Scorre il capitolo avanti e indietro per validare la cache (diagnostica).</summary>
    private async Task RunStressAsync(MainWindow window)
    {
        if (window.Content is not FrameworkElement content)
        {
            Shutdown();
            return;
        }

        window.Content = null;
        window.InitialiseForRender();

        var size = new Size(1600, 1000);
        var bounds = new Rect(size);

        var wait = System.Diagnostics.Stopwatch.StartNew();
        while (!window.IsChapterReady && window.IsLoadingChapter && wait.Elapsed < TimeSpan.FromMinutes(3))
        {
            content.Measure(size);
            content.Arrange(bounds);
            await Task.Delay(100);
        }

        double[] steps = { 0, 30000, 60000, 90000, 120000, 90000, 60000, 30000, 0, 150000, 105000 };
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        foreach (var offset in steps)
        {
            window.ApplyRenderOptions(0, offset + 1);

            for (var frame = 0; frame < 20; frame++)
            {
                content.Measure(size);
                content.Arrange(bounds);
                content.UpdateLayout();
                await Task.Delay(60);
            }

            Diag.Log($"stress offset={offset} elapsed={stopwatch.ElapsedMilliseconds}ms");
        }

        var snapshot = Path.Combine(Path.GetTempPath(), "manhwareader-stress.png");
        try
        {
            SavePng(content, snapshot, size);
            Diag.Log("stress snapshot: " + snapshot);
        }
        catch (Exception ex)
        {
            Diag.Log("stress snapshot fallito: " + ex.Message);
        }

        Shutdown();
    }

    private static void SavePng(Visual visual, string target, Size size)
    {
        var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = File.Create(target);
        encoder.Save(stream);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Diag.Log("UNHANDLED: " + e.Exception);

        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ManhwaReader");
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "crash.log"),
                $"{DateTime.Now:O}{Environment.NewLine}{e.Exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // il log non deve mai mascherare l'errore originale
        }

        e.Handled = true;

        // In modalità diagnostica non aprire finestre: il log basta.
        if (Environment.GetEnvironmentVariable("MANHWA_DIAG") == "1")
        {
            Shutdown();
            return;
        }

        MessageBox.Show(e.Exception.Message, "ManhwaReader", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
