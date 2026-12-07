namespace ManhwaReader.Core.Comics;

/// <summary>Una sequenza ordinata di tavole, da una cartella o da un archivio.</summary>
public interface IComicChapter : IDisposable
{
    string Title { get; }

    IReadOnlyList<ComicPage> Pages { get; }

    /// <summary>Apre il contenuto codificato della tavola. Lo stream restituito va disposto dal chiamante.</summary>
    Stream OpenPage(ComicPage page);
}
