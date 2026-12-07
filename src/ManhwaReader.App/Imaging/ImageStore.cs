using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ManhwaReader.Core.Comics;
using ManhwaReader.Core.Imaging;
using SkiaSharp;

namespace ManhwaReader.App.Imaging;

/// <summary>
/// Cache delle tavole spezzate in strisce ("tile") da 1024 px di altezza.
/// Le tavole dei webtoon sono alte anche 10.000 px: tenerle intere costa decine di MB
/// per tavola e supera i limiti di texture del renderer, per cui si disegnano a pezzi.
///
/// La cache è a granularità di tavola: una tavola è presente con tutte le sue strisce
/// oppure non c'è. Con l'eviction a singole strisce una tavola poteva restare in cache a
/// metà, venire ridecodificata e reinserire le strisce già presenti, gonfiando il
/// conteggio della memoria fino a svuotare la cache a una striscia per tavola.
/// </summary>
internal sealed class ImageStore : IDisposable
{
    public const int TileHeightPixels = 1024;

    private const int MaxAttempts = 3;

    private readonly IComicChapter _chapter;
    private readonly Dispatcher _dispatcher;
    private readonly long _budgetBytes;

    private readonly object _sync = new();
    private readonly Dictionary<PageKey, CachedPage> _pages = new();
    private readonly LinkedList<PageKey> _lru = new();
    private readonly HashSet<PageKey> _pagesInFlight = new();
    private readonly Dictionary<PageKey, int> _attempts = new();
    private readonly HashSet<PageKey> _givenUp = new();

    private readonly SemaphoreSlim _decodeGate = new(2, 2);
    private readonly CancellationTokenSource _cancellation = new();

    private long _bytes;
    private int _notifyScheduled;
    private bool _disposed;

    public ImageStore(IComicChapter chapter, Dispatcher dispatcher, int cacheMegabytes)
    {
        _chapter = chapter;
        _dispatcher = dispatcher;
        _budgetBytes = Math.Max(64, cacheMegabytes) * 1024L * 1024L;
    }

    public event Action? Changed;

    public BitmapSource? Lookup(string pageKey, int bucket, int tile)
    {
        var key = new PageKey(pageKey, bucket);

        lock (_sync)
        {
            if (!_pages.TryGetValue(key, out var page)) return null;
            Touch(key);
            return page.Tiles.TryGetValue(tile, out var bitmap) ? bitmap : null;
        }
    }

    /// <summary>
    /// Chiede la tavola che contiene la striscia indicata. La decodifica produce tutte le
    /// strisce della tavola: se ne serve una, servono tutte.
    /// </summary>
    public void Request(ComicPage page, int bucket, int tile)
    {
        if (_disposed) return;

        var key = new PageKey(page.Key, bucket);

        lock (_sync)
        {
            if (_pages.ContainsKey(key) || _pagesInFlight.Contains(key) || _givenUp.Contains(key)) return;
            _pagesInFlight.Add(key);
        }

        _ = DecodePageAsync(page, bucket, key);
    }

    public bool IsUnreadable(string pageKey)
    {
        lock (_sync)
        {
            return _givenUp.Any(key => key.Key == pageKey);
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _pages.Clear();
            _lru.Clear();
            _bytes = 0;
        }

        try
        {
            _cancellation.Cancel();
        }
        catch
        {
            // già annullato
        }
    }

    private async Task DecodePageAsync(ComicPage page, int bucket, PageKey pageKey)
    {
        List<(int Index, BitmapSource Bitmap)>? tiles = null;

        try
        {
            await _decodeGate.WaitAsync(_cancellation.Token).ConfigureAwait(false);
            try
            {
                using var stream = _chapter.OpenPage(page);
                using var full = ImageDecoder.DecodeNative(stream);
                if (full is not null) tiles = Slice(full, bucket);
            }
            finally
            {
                _decodeGate.Release();
            }
        }
        catch
        {
            // capitolo chiuso, stream non disponibile, memoria: la tavola resta un segnaposto
        }

        bool notify;

        lock (_sync)
        {
            _pagesInFlight.Remove(pageKey);
            notify = !_disposed;

            if (_disposed)
            {
                // in smaltimento
            }
            else if (tiles is null || tiles.Count == 0)
            {
                var attempts = _attempts.TryGetValue(pageKey, out var previous) ? previous + 1 : 1;
                _attempts[pageKey] = attempts;
                if (attempts >= MaxAttempts) _givenUp.Add(pageKey);

                // Libera memoria prima di riprovare: spesso il fallimento è una decodifica
                // che non trova spazio, e una cache piena non aiuta.
                EvictTo(_budgetBytes / 2);
                Diag.Log($"decode FAIL {page.Name} tentativo {attempts}");
            }
            else
            {
                AddPage(pageKey, tiles);
                Diag.Log($"decode {page.Name} bucket={bucket} -> {tiles.Count} tile, cache={_bytes / (1024 * 1024)}MB/{_budgetBytes / (1024 * 1024)}MB, tavole={_pages.Count}");
            }
        }

        if (notify) NotifyChanged();
    }

    private void AddPage(PageKey key, List<(int Index, BitmapSource Bitmap)> tiles)
    {
        if (_pages.TryGetValue(key, out var existing))
        {
            // Sostituzione: niente doppio conteggio, niente nodo duplicato nella LRU.
            _bytes -= existing.Bytes;
            var node = _lru.Find(key);
            if (node is not null) _lru.Remove(node);
            _pages.Remove(key);
        }

        var map = new Dictionary<int, BitmapSource>(tiles.Count);
        long bytes = 0;

        foreach (var (index, bitmap) in tiles)
        {
            map[index] = bitmap;
            bytes += (long)bitmap.PixelWidth * bitmap.PixelHeight * 4;
        }

        _pages[key] = new CachedPage(map, bytes);
        _bytes += bytes;
        _lru.AddLast(key);

        Evict();
    }

    private void Evict()
    {
        while (_bytes > _budgetBytes && _lru.Count > 1)
        {
            RemoveOldestPage();
        }
    }

    private void EvictTo(long targetBytes)
    {
        while (_bytes > targetBytes && _lru.Count > 1)
        {
            RemoveOldestPage();
        }
    }

    private void RemoveOldestPage()
    {
        var oldest = _lru.First!.Value;
        _lru.RemoveFirst();

        if (_pages.Remove(oldest, out var page)) _bytes -= page.Bytes;
    }

    private void Touch(PageKey key)
    {
        var node = _lru.Find(key);
        if (node is null) return;

        _lru.Remove(node);
        _lru.AddLast(node);
    }

    private static List<(int Index, BitmapSource Bitmap)> Slice(SKBitmap source, int targetWidth)
    {
        int nativeWidth = source.Width;
        int nativeHeight = source.Height;

        var scale = nativeWidth > targetWidth && targetWidth > 0
            ? (double)targetWidth / nativeWidth
            : 1.0;

        int outputWidth = Math.Max(1, (int)Math.Round(nativeWidth * scale));
        int outputHeight = Math.Max(1, (int)Math.Round(nativeHeight * scale));
        int count = (outputHeight + TileHeightPixels - 1) / TileHeightPixels;

        var result = new List<(int, BitmapSource)>(count);
        var sampling = new SKSamplingOptions(SKCubicResampler.Mitchell);
        using var image = SKImage.FromBitmap(source);

        for (int index = 0; index < count; index++)
        {
            int outputTop = index * TileHeightPixels;
            int outputTileHeight = Math.Min(TileHeightPixels, outputHeight - outputTop);

            int sourceTop = Math.Clamp((int)Math.Floor(outputTop / scale), 0, nativeHeight - 1);
            int sourceBottom = Math.Clamp((int)Math.Ceiling((outputTop + outputTileHeight) / scale),
                sourceTop + 1, nativeHeight);

            var info = new SKImageInfo(outputWidth, outputTileHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var tile = new SKBitmap(info);

            using (var canvas = new SKCanvas(tile))
            {
                var sourceRect = new SKRect(0, sourceTop, nativeWidth, sourceBottom);
                var destinationRect = new SKRect(0, 0, outputWidth, outputTileHeight);
                canvas.DrawImage(image, sourceRect, destinationRect, sampling, null);
            }

            result.Add((index, ToBitmapSource(tile)));
        }

        return result;
    }

    private void NotifyChanged()
    {
        if (Interlocked.Exchange(ref _notifyScheduled, 1) == 1) return;

        _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            Interlocked.Exchange(ref _notifyScheduled, 0);
            Changed?.Invoke();
        }));
    }

    private static BitmapSource ToBitmapSource(SKBitmap bitmap)
    {
        if (bitmap.ColorType != SKColorType.Bgra8888)
        {
            using var converted = bitmap.Copy(SKColorType.Bgra8888)
                                  ?? throw new InvalidOperationException("Conversione colore non riuscita.");

            IntPtr convertedPixels = converted.GetPixels();
            var convertedSource = BitmapSource.Create(converted.Width, converted.Height, 96, 96,
                PixelFormats.Pbgra32, null, convertedPixels, converted.RowBytes * converted.Height,
                converted.RowBytes);
            convertedSource.Freeze();
            return convertedSource;
        }

        IntPtr pixels = bitmap.GetPixels();
        var source = BitmapSource.Create(bitmap.Width, bitmap.Height, 96, 96,
            PixelFormats.Pbgra32, null, pixels, bitmap.RowBytes * bitmap.Height, bitmap.RowBytes);
        source.Freeze();
        return source;
    }

    private readonly record struct PageKey(string Key, int Bucket);

    private sealed record CachedPage(Dictionary<int, BitmapSource> Tiles, long Bytes);
}
