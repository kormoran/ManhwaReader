using System.IO;

namespace ManhwaReader.App;

/// <summary>Log diagnostico su file temporaneo, attivo solo con MANHWA_DIAG=1.</summary>
internal static class Diag
{
    private static readonly bool Enabled = Environment.GetEnvironmentVariable("MANHWA_DIAG") == "1";
    private static readonly object Sync = new();

    private static readonly string Path =
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "manhwareader-diag.log");

    public static void Log(string message)
    {
        if (!Enabled) return;

        try
        {
            lock (Sync)
            {
                File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // la diagnostica non deve mai interrompere l'app
        }
    }
}
