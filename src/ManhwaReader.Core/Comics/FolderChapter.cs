using ManhwaReader.Core.Text;

namespace ManhwaReader.Core.Comics;

/// <summary>Capitolo composto dai file immagine presenti in una cartella.</summary>
public sealed class FolderChapter : IComicChapter
{
    private readonly string _root;

    public FolderChapter(string directory, bool recursive = false, string? title = null)
    {
        _root = Path.GetFullPath(directory);
        Title = title ?? new DirectoryInfo(_root).Name;

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = recursive,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
            MatchType = MatchType.Simple,
        };

        var relatives = new List<string>();
        foreach (var file in Directory.EnumerateFiles(_root, "*", options))
        {
            var relative = Path.GetRelativePath(_root, file);
            if (!ImageFiles.IsImage(file) || ImageFiles.IsJunk(relative)) continue;
            relatives.Add(relative);
        }

        relatives.Sort(NaturalComparer.Instance);

        var pages = new List<ComicPage>(relatives.Count);
        for (int i = 0; i < relatives.Count; i++)
        {
            pages.Add(new ComicPage(i, relatives[i], Path.GetFileName(relatives[i])));
        }

        Pages = pages;
    }

    public string Title { get; }

    public IReadOnlyList<ComicPage> Pages { get; }

    public Stream OpenPage(ComicPage page) =>
        new FileStream(Path.Combine(_root, page.Key), FileMode.Open, FileAccess.Read, FileShare.Read,
            1 << 16, FileOptions.SequentialScan);

    public void Dispose()
    {
    }
}
