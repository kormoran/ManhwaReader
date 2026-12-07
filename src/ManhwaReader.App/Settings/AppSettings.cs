using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace ManhwaReader.App.Settings;

/// <summary>Parametri dell'applicazione, salvati in %LOCALAPPDATA%\ManhwaReader\settings.json.</summary>
public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public double ArrowStepPixels { get; set; } = 90;

    public double WheelStepPixels { get; set; } = 110;

    /// <summary>Frazione di schermata percorsa da PageUp/PageDown (0,5 = metà).</summary>
    public double PageStepRatio { get; set; } = 0.9;

    /// <summary>Costante di smorzamento dello scorrimento, in millisecondi.</summary>
    public double ScrollSmoothingMs { get; set; } = 55;

    public int CacheMegabytes { get; set; } = 192;

    /// <summary>Spazio fra una tavola e la successiva, in DIP. Zero = tavole unite.</summary>
    public double PageGapPixels { get; set; } = 2;

    public double LeftPanelWidth { get; set; } = 380;

    public string ReaderBackground { get; set; } = "scuro";

    /// <summary>Codice della lingua dell'interfaccia (it, en, zh, hi, es, fr, ar, bn, ru, pt, ur).</summary>
    public string Language { get; set; } = "it";

    public string? StartFolder { get; set; }

    /// <summary>Percorso del file, sovrascrivibile con MANHWA_SETTINGS (usato dai test).</summary>
    [JsonIgnore]
    public static string FilePath
    {
        get
        {
            var custom = Environment.GetEnvironmentVariable("MANHWA_SETTINGS");
            if (!string.IsNullOrWhiteSpace(custom)) return custom;

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ManhwaReader", "settings.json");
        }
    }

    [JsonIgnore]
    public Color BackgroundColor => ReaderBackground switch
    {
        "nero" => Color.FromRgb(0x00, 0x00, 0x00),
        "grigio" => Color.FromRgb(0x2A, 0x2A, 0x2A),
        "bianco" => Color.FromRgb(0xF4, 0xF4, 0xF4),
        "seppia" => Color.FromRgb(0xF2, 0xE8, 0xD5),
        _ => Color.FromRgb(0x10, 0x10, 0x10),
    };

    /// <summary>Ultimo percorso usato per leggere o scrivere le impostazioni.</summary>
    [JsonIgnore]
    public string? LastPath { get; private set; }

    public static AppSettings Load()
    {
        foreach (var path in CandidatePaths())
        {
            try
            {
                if (!File.Exists(path)) continue;

                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
                if (loaded is null) continue;

                loaded.LastPath = path;
                Diag.Log($"settings letti da '{path}'");
                return loaded;
            }
            catch (Exception ex)
            {
                Diag.Log($"settings non leggibili da '{path}': {ex.Message}");
            }
        }

        return new AppSettings();
    }

    /// <summary>
    /// Salva le impostazioni. Restituisce null se è andata bene, altrimenti il messaggio
    /// d'errore: il chiamante deve mostrarlo, perché un salvataggio fallito in silenzio
    /// fa sembrare che l'app "dimentichi" le preferenze.
    /// </summary>
    public string? Save()
    {
        string? firstError = null;

        foreach (var path in CandidatePaths())
        {
            try
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
                LastPath = path;
                Diag.Log($"settings salvati in '{path}'");
                return null;
            }
            catch (Exception ex)
            {
                firstError ??= $"{path}: {ex.Message}";
                Diag.Log($"settings non salvabili in '{path}': {ex.Message}");
            }
        }

        return firstError ?? "Percorso delle impostazioni non disponibile.";
    }

    private static IEnumerable<string> CandidatePaths()
    {
        var custom = Environment.GetEnvironmentVariable("MANHWA_SETTINGS");
        if (!string.IsNullOrWhiteSpace(custom))
        {
            yield return custom;
            yield break;
        }

        yield return FilePath;

        // Ripieghi: cartella roaming, poi accanto all'exe (installazioni in Program Files
        // dove l'utente non può scrivere nella cartella dell'applicazione).
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ManhwaReader", "settings.json");

        yield return Path.Combine(AppContext.BaseDirectory, "ManhwaReader.settings.json");
    }

    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}
