using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace ManhwaReader.Core.Comics;

/// <summary>
/// Estrae un archivio compresso (RAR, TAR, TAR.GZ) in una cache su disco e restituisce la cartella.
/// ZIP non passa di qui: viene letto in modo diretto da <see cref="ZipChapter"/>.
/// </summary>
public static class ArchiveExtractor
{
    private static readonly string CacheRoot = ResolveCacheRoot();

    private static string ResolveCacheRoot()
    {
        var custom = Environment.GetEnvironmentVariable("MANHWA_CACHE");
        if (!string.IsNullOrWhiteSpace(custom)) return custom;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ManhwaReader", "cache", "archives");
    }

    private static readonly object Sync = new();
    private static string? _sevenZip;
    private static bool _sevenZipProbed;
    private static string? _bsdTar;
    private static bool _bsdTarProbed;

    public static string Extract(string archivePath, CancellationToken cancellationToken = default)
    {
        var info = new FileInfo(archivePath);
        var fingerprint = $"{info.FullName.ToLowerInvariant()}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)))[..24];
        var target = Path.Combine(CacheRoot, hash);
        var marker = Path.Combine(target, ".complete");

        if (File.Exists(marker)) return target;

        lock (Sync)
        {
            if (File.Exists(marker)) return target;

            if (Directory.Exists(target)) TryDelete(target);
            Directory.CreateDirectory(target);

            try
            {
                RunExtraction(archivePath, target, cancellationToken);
                File.WriteAllText(marker, DateTime.UtcNow.ToString("O"));
                return target;
            }
            catch
            {
                TryDelete(target);
                throw;
            }
        }
    }

    /// <summary>Percorso dell'archivio estratto, se esiste già in cache; altrimenti null.</summary>
    public static string? GetCachedFolder(string archivePath)
    {
        var info = new FileInfo(archivePath);
        var fingerprint = $"{info.FullName.ToLowerInvariant()}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)))[..24];
        var target = Path.Combine(CacheRoot, hash);
        return File.Exists(Path.Combine(target, ".complete")) ? target : null;
    }

    public static string? FindSevenZip()
    {
        if (_sevenZipProbed) return _sevenZip;
        _sevenZipProbed = true;

        // Usato dai test per simulare una macchina senza 7-Zip.
        if (Environment.GetEnvironmentVariable("MANHWA_NO_EXTERNAL_ARCHIVE_TOOLS") == "1") return null;

        var overridePath = Environment.GetEnvironmentVariable("MANHWA_7ZIP");
        if (!string.IsNullOrWhiteSpace(overridePath) && File.Exists(overridePath))
        {
            _sevenZip = overridePath;
            return _sevenZip;
        }

        foreach (var candidate in new[]
                 {
                     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip", "7z.exe"),
                     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "7-Zip", "7z.exe"),
                 })
        {
            if (File.Exists(candidate))
            {
                _sevenZip = candidate;
                return _sevenZip;
            }
        }

        _sevenZip = FindOnPath("7z.exe") ?? FindOnPath("7za.exe");
        return _sevenZip;
    }

    public static string? FindBsdTar()
    {
        if (_bsdTarProbed) return _bsdTar;
        _bsdTarProbed = true;

        if (Environment.GetEnvironmentVariable("MANHWA_NO_EXTERNAL_ARCHIVE_TOOLS") == "1") return null;

        var systemTar = Path.Combine(Environment.SystemDirectory, "tar.exe");
        _bsdTar = File.Exists(systemTar) ? systemTar : FindOnPath("tar.exe");
        return _bsdTar;
    }

    private static void RunExtraction(string archivePath, string target, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        // RAR: prima SharpCompress (nessuno strumento esterno), poi 7-Zip, poi tar.
        if (IsRar(archivePath) && RarExtraction.TryExtract(archivePath, target, cancellationToken)) return;
        if (IsRar(archivePath)) errors.Add("SharpCompress: estrazione non riuscita");

        var sevenZip = FindSevenZip();
        if (sevenZip is not null)
        {
            var (code, output) = Run(sevenZip, new[] { "x", "-y", "-bd", "-bso0", "-bsp0", $"-o{target}", archivePath }, target, cancellationToken);
            if (code == 0) return;
            errors.Add($"7-Zip (codice {code}): {Trim(output)}");
        }

        var tar = FindBsdTar();
        if (tar is not null)
        {
            var (code, output) = Run(tar, new[] { "-x", "-f", archivePath, "-C", target }, target, cancellationToken);
            if (code == 0) return;
            errors.Add($"tar (codice {code}): {Trim(output)}");
        }

        if (sevenZip is null && tar is null)
        {
            throw new ComicException("error.archiveTool");
        }

        System.Diagnostics.Debug.WriteLine("Estrazione non riuscita: " + string.Join(" | ", errors));
        throw new ComicException("error.extractFailed");
    }

    private static (int Code, string Output) Run(string exe, string[] args, string workingDirectory, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(exe)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory,
        };

        foreach (var arg in args) startInfo.ArgumentList.Add(arg);

        var output = new StringBuilder();
        using var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (output) output.AppendLine(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (output) output.AppendLine(e.Data);
        };

        if (!process.Start()) throw new ComicException("error.startFailed", exe);

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit((int)TimeSpan.FromMinutes(15).TotalMilliseconds))
        {
            try { process.Kill(entireProcessTree: true); } catch { /* best effort */ }
            throw new ComicException("error.extractTimeout", Path.GetFileName(exe));
        }

        process.WaitForExit();
        cancellationToken.ThrowIfCancellationRequested();

        lock (output) return (process.ExitCode, output.ToString());
    }

    private static bool IsRar(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".rar", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".cbr", StringComparison.OrdinalIgnoreCase);
    }

    private static string Trim(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return lines.Length == 0 ? "(nessun dettaglio)" : string.Join(" | ", lines.TakeLast(4));
    }

    private static string? FindOnPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path)) return null;

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(directory.Trim('"'), fileName);
                if (File.Exists(candidate)) return candidate;
            }
            catch
            {
                // voce di PATH malformata: ignora
            }
        }

        return null;
    }

    private static void TryDelete(string directory)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
                return;
            }
            catch
            {
                Thread.Sleep(80);
            }
        }
    }
}
