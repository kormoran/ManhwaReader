using System.Diagnostics;
using SharpCompress.Archives.Rar;
using SharpCompress.Readers;

namespace ManhwaReader.Core.Comics;

/// <summary>
/// Estrae un archivio RAR (anche multi-volume) usando SharpCompress, senza strumenti esterni.
/// Usata per gli archivi solidi e come primo tentativo per tutti i RAR.
/// </summary>
internal static class RarExtraction
{
    public static bool TryExtract(string archivePath, string target, CancellationToken cancellationToken)
    {
        var volumes = RarVolumes.Find(archivePath);
        if (volumes.Count == 0) return false;

        try
        {
            using var archive = RarArchive.OpenArchive(volumes, new ReaderOptions { LeaveStreamOpen = false });
            if (archive.IsEncrypted) return false;

            // SharpCompress permette la lettura sequenziale (ExtractAllEntries) solo sui
            // solidi: per gli altri si estrae voce per voce.
            if (archive.IsSolid)
            {
                using var reader = archive.ExtractAllEntries();

                while (reader.MoveToNextEntry())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!IsWanted(reader.Entry)) continue;

                    using var input = reader.OpenEntryStream();
                    WriteEntry(target, reader.Entry.Key!, input);
                }
            }
            else
            {
                foreach (var entry in archive.Entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!IsWanted(entry)) continue;

                    using var input = entry.OpenEntryStream();
                    WriteEntry(target, entry.Key!, input);
                }
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RAR (SharpCompress) non estraibile: {ex.Message}");
            return false;
        }
    }

    private static bool IsWanted(SharpCompress.Common.IEntry entry) =>
        !entry.IsDirectory &&
        !string.IsNullOrEmpty(entry.Key) &&
        ImageFiles.IsImage(entry.Key!) &&
        !ImageFiles.IsJunk(entry.Key!);

    private static void WriteEntry(string target, string key, Stream input)
    {
        var relative = Sanitize(key);
        if (relative is null) return;

        var destination = Path.Combine(target, relative);
        var directory = Path.GetDirectoryName(destination);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        using var output = File.Create(destination);
        input.CopyTo(output);
    }

    /// <summary>Normalizza il percorso della voce e scarta quelli che uscirebbero dalla cartella.</summary>
    private static string? Sanitize(string entryKey)
    {
        var parts = entryKey.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var safe = new List<string>(parts.Length);

        foreach (var part in parts)
        {
            if (part is "." or "..") return null;
            if (part.Contains(':')) return null;
            safe.Add(part.Trim());
        }

        return safe.Count == 0 ? null : Path.Combine(safe.ToArray());
    }
}
