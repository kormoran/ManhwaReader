using ManhwaReader.Core.Comics;

namespace ManhwaReader.Core.Imaging;

public static class ChapterProbe
{
    /// <summary>Legge le dimensioni di tutte le tavole, in parallelo.</summary>
    public static PixelSize[] ReadSizes(IComicChapter chapter, CancellationToken cancellationToken = default,
        IProgress<string>? progress = null)
    {
        var pages = chapter.Pages;
        var sizes = new PixelSize[pages.Count];
        var completed = 0;

        Parallel.For(0, pages.Count,
            new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
            i =>
            {
                try
                {
                    using var stream = chapter.OpenPage(pages[i]);
                    sizes[i] = ImageProbe.TryRead(stream) ?? default;
                }
                catch
                {
                    sizes[i] = default;
                }

                var done = Interlocked.Increment(ref completed);
                if (progress is not null && (done % 100 == 0 || done == pages.Count))
                {
                    progress.Report($"Lettura tavole {done}/{pages.Count}…");
                }
            });

        return sizes;
    }
}
