using System.Globalization;
using System.Text.RegularExpressions;
using SharpCompress.Archives;
using SharpCompress.Archives.Rar;
using SharpCompress.Readers;
using ManhwaReader.Core.Text;

namespace ManhwaReader.Core.Comics;

/// <summary>
/// Capitolo letto direttamente da un archivio RAR (anche multi-volume) senza estrarlo.
/// Per gli archivi solidi la lettura casuale costerebbe troppo: in quel caso
/// <see cref="TryOpen"/> restituisce null e si passa all'estrazione in cache.
/// </summary>
public sealed class RarChapter : IComicChapter
{
    private readonly IRarArchive _archive;
    private readonly Dictionary<string, IArchiveEntry> _entries;
    private readonly object _sync = new();

    private RarChapter(string title, IRarArchive archive, IReadOnlyList<ComicPage> pages,
        Dictionary<string, IArchiveEntry> entries)
    {
        Title = title;
        _archive = archive;
        Pages = pages;
        _entries = entries;
    }

    public string Title { get; }

    public IReadOnlyList<ComicPage> Pages { get; }

    /// <summary>Apre il RAR se è leggibile in modo casuale; null se solido, cifrato o illeggibile.</summary>
    public static RarChapter? TryOpen(string path)
    {
        var volumes = RarVolumes.Find(path);
        if (volumes.Count == 0) return null;

        IRarArchive? archive = null;

        try
        {
            archive = RarArchive.OpenArchive(volumes, new ReaderOptions { LeaveStreamOpen = false });
            if (archive.IsSolid || archive.IsEncrypted) return null;

            var entries = new List<IArchiveEntry>();
            foreach (var entry in archive.Entries)
            {
                if (entry.IsDirectory) continue;

                var key = entry.Key;
                if (string.IsNullOrEmpty(key)) continue;
                if (!ImageFiles.IsImage(key) || ImageFiles.IsJunk(key)) continue;

                entries.Add(entry);
            }

            entries.Sort((left, right) => NaturalComparer.Instance.Compare(left.Key, right.Key));
            if (entries.Count == 0) return null;

            var pages = new List<ComicPage>(entries.Count);
            var map = new Dictionary<string, IArchiveEntry>(entries.Count, StringComparer.Ordinal);

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var key = entry.Key!;
                // La chiave può ripetersi con separatori diversi: si normalizza.
                key = key.Replace('\\', '/');

                pages.Add(new ComicPage(i, key, Path.GetFileName(key)));
                map[key] = entry;
            }

            var chapter = new RarChapter(Path.GetFileNameWithoutExtension(path), archive, pages, map);
            archive = null;
            return chapter;
        }
        catch
        {
            archive?.Dispose();
            return null;
        }
    }

    public Stream OpenPage(ComicPage page)
    {
        lock (_sync)
        {
            if (!_entries.TryGetValue(page.Key, out var entry))
            {
                throw new FileNotFoundException($"Voce non trovata nell'archivio: {page.Key}");
            }

            using var compressed = entry.OpenEntryStream();
            var buffer = new MemoryStream((int)Math.Min(Math.Max(entry.Size, 1024), 64L << 20));
            compressed.CopyTo(buffer);
            buffer.Position = 0;
            return buffer;
        }
    }

    public void Dispose()
    {
        _archive.Dispose();
    }
}

/// <summary>Trova l'insieme di volumi di un archivio RAR multi-volume.</summary>
public static class RarVolumes
{
    private static readonly Regex PartPattern = new(@"^(?<base>.+)\.part(?<n>\d+)\.rar$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);


    /// <summary>
    /// Restituisce i volumi in ordine: singolo file, `nome.partN.rar` oppure la serie
    /// `nome.rar` + `nome.r00`, `nome.r01`…
    /// </summary>
    public static IReadOnlyList<FileInfo> Find(string path)
    {
        var full = Path.GetFullPath(path);
        var info = new FileInfo(full);
        if (!info.Exists) return Array.Empty<FileInfo>();

        var directory = info.Directory;
        if (directory is null) return new[] { info };

        var part = PartPattern.Match(info.Name);
        if (part.Success)
        {
            var baseName = part.Groups["base"].Value;

            var volumes = new List<FileInfo>();
            foreach (var file in directory.EnumerateFiles())
            {
                var candidate = PartPattern.Match(file.Name);
                if (!candidate.Success) continue;
                if (!string.Equals(candidate.Groups["base"].Value, baseName, StringComparison.OrdinalIgnoreCase)) continue;

                volumes.Add(new FileInfo(file.FullName));
            }

            volumes.Sort((left, right) => PartNumber(left.Name).CompareTo(PartNumber(right.Name)));
            return volumes.Count > 0 ? volumes : new[] { info };
        }

        if (!info.Extension.Equals(".rar", StringComparison.OrdinalIgnoreCase)) return new[] { info };

        var stem = Path.GetFileNameWithoutExtension(info.Name);
        var set = new List<FileInfo> { info };

        for (var index = 0; index < 1000; index++)
        {
            var candidate = new FileInfo(Path.Combine(directory.FullName,
                stem + ".r" + index.ToString("00", CultureInfo.InvariantCulture)));

            if (!candidate.Exists) break;
            set.Add(candidate);
        }

        return set;
    }


    private static int PartNumber(string fileName)
    {
        var match = PartPattern.Match(fileName);
        return match.Success && int.TryParse(match.Groups["n"].Value, NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var number)
            ? number
            : int.MaxValue;
    }
}
