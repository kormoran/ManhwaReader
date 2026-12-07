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

        if (!File.Exists(path)) throw new ComicException("error.notFound", path);

        var name = Path.GetFileName(path);
        var extension = name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
            ? "tar.gz"
            : Path.GetExtension(name).TrimStart('.').ToLowerInvariant();

        return extension switch
        {
            "zip" or "cbz" => EnsureHasImages(new ZipChapter(path), path),
            "rar" or "cbr" => OpenRar(path, cancellationToken),
            "tar" or "tgz" or "tar.gz" => EnsureHasImages(
                new FolderChapter(ArchiveExtractor.Extract(path, cancellationToken), recursive: true,
                    title: Path.GetFileNameWithoutExtension(name)),
                path),
            _ => throw new ComicException("error.unsupported", name),
        };
    }

    /// <summary>RAR: lettura diretta se non è solido, altrimenti estrazione in cache.</summary>
    private static IComicChapter OpenRar(string path, CancellationToken cancellationToken)
    {
        var direct = RarChapter.TryOpen(path);
        if (direct is not null) return EnsureHasImages(direct, path);

        return EnsureHasImages(
            new FolderChapter(ArchiveExtractor.Extract(path, cancellationToken), recursive: true,
                title: Path.GetFileNameWithoutExtension(path)),
            path);
    }

    private static IComicChapter EnsureHasImages(IComicChapter chapter, string path)
    {
        if (chapter.Pages.Count > 0) return chapter;

        chapter.Dispose();
        throw new ComicException("error.noImages", Path.GetFileName(path));
    }
}
