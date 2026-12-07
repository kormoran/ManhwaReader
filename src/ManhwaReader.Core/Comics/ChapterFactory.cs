namespace ManhwaReader.Core.Comics;

/// <summary>Apre un capitolo da una cartella o da un archivio (ZIP, RAR, TAR, TAR.GZ, CBZ, CBR).</summary>
public static class ChapterFactory
{
    private static readonly string[] ArchiveExtensions =
    {
        ".zip", ".rar", ".tar", ".tgz", ".cbz", ".cbr",
    };

    public static bool IsArchive(string path)
    {
        var name = Path.GetFileName(path);
        if (name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return true;

        var extension = Path.GetExtension(name);
        return ArchiveExtensions.Any(e => extension.Equals(e, StringComparison.OrdinalIgnoreCase));
    }

    public static IComicChapter Open(string path, CancellationToken cancellationToken = default)
    {
        if (Directory.Exists(path))
        {
            return EnsureHasImages(new FolderChapter(path), path);
        }

        if (!File.Exists(path)) throw new FileNotFoundException("Percorso inesistente.", path);

        var name = Path.GetFileName(path);
        var extension = name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
            ? "tar.gz"
            : Path.GetExtension(name).TrimStart('.').ToLowerInvariant();

        return extension switch
        {
            "zip" or "cbz" => EnsureHasImages(new ZipChapter(path), path),
            "rar" or "cbr" or "tar" or "tgz" or "tar.gz" => EnsureHasImages(
                new FolderChapter(ArchiveExtractor.Extract(path, cancellationToken), recursive: true,
                    title: Path.GetFileNameWithoutExtension(name)),
                path),
            _ => throw new NotSupportedException($"Formato non supportato: {name}"),
        };
    }

    private static IComicChapter EnsureHasImages(IComicChapter chapter, string path)
    {
        if (chapter.Pages.Count > 0) return chapter;

        chapter.Dispose();
        throw new InvalidDataException($"Nessuna immagine .webp/.jpg/.png trovata in: {Path.GetFileName(path)}");
    }
}
