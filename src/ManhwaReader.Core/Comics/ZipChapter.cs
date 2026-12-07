using System.IO.Compression;
using ManhwaReader.Core.Text;

namespace ManhwaReader.Core.Comics;

/// <summary>Capitolo letto direttamente da un archivio ZIP, senza estrarlo.</summary>
public sealed class ZipChapter : IComicChapter
{
    private readonly FileStream _file;
    private readonly ZipArchive _archive;
    private readonly object _sync = new();

    public ZipChapter(string path)
    {
        _file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        _archive = new ZipArchive(_file, ZipArchiveMode.Read, leaveOpen: true);
        Title = Path.GetFileNameWithoutExtension(path);

        var names = new List<string>();
        foreach (var entry in _archive.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            if (name.EndsWith('/')) continue;
            if (!ImageFiles.IsImage(name) || ImageFiles.IsJunk(name)) continue;
            names.Add(name);
        }

        names.Sort(NaturalComparer.Instance);

        var pages = new List<ComicPage>(names.Count);
        for (int i = 0; i < names.Count; i++)
        {
            pages.Add(new ComicPage(i, names[i], Path.GetFileName(names[i])));
        }

        Pages = pages;
    }

    public string Title { get; }

    public IReadOnlyList<ComicPage> Pages { get; }

    public Stream OpenPage(ComicPage page)
    {
        lock (_sync)
        {
            var entry = _archive.GetEntry(page.Key)
                        ?? throw new FileNotFoundException($"Voce non trovata nell'archivio: {page.Key}");

            using var compressed = entry.Open();
            var buffer = new MemoryStream((int)Math.Min(Math.Max(entry.Length, 1024), 64L << 20));
            compressed.CopyTo(buffer);
            buffer.Position = 0;
            return buffer;
        }
    }

    public void Dispose()
    {
        _archive.Dispose();
        _file.Dispose();
    }
}
