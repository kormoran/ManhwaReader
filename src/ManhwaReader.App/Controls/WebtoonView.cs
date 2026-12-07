using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ManhwaReader.App.Imaging;
using ManhwaReader.App.Localization;
using ManhwaReader.Core;
using ManhwaReader.Core.Comics;
using ManhwaReader.Core.Layout;

namespace ManhwaReader.App.Controls;

public sealed class VisiblePageEventArgs : EventArgs
{
    public VisiblePageEventArgs(int page, int total)
    {
        Page = page;
        Total = total;
    }

    /// <summary>Numero della tavola mostrata, a partire da 1.</summary>
    public int Page { get; }

    public int Total { get; }
}

/// <summary>
/// Pannello di lettura: disegna le tavole una sotto l'altra alla larghezza del pannello e
/// scorre in modo continuo, senza scatti ai confini fra una tavola e la successiva.
/// Le tavole sono disegnate a strisce (tile) per non tenere in memoria immagini da decine di MB.
/// </summary>
public sealed class WebtoonView : FrameworkElement
{
    private static readonly Brush PlaceholderBrush = Freeze(Color.FromRgb(0x17, 0x17, 0x17));
    private static readonly Brush StatusBrush = Freeze(Color.FromRgb(0x8A, 0x8A, 0x8A));
    private static readonly Brush ErrorBrush = Freeze(Color.FromRgb(0xD9, 0x7A, 0x6A));

    private readonly ChapterLayout _layout = new();

    private IComicChapter? _chapter;
    private PixelSize[] _sizes = Array.Empty<PixelSize>();
    private ImageStore? _store;
    private Brush _backgroundBrush = Freeze(Color.FromRgb(0x10, 0x10, 0x10));
    private string _status = string.Empty;
    private string _statusKey = "viewer.empty";
    private object?[] _statusArgs = Array.Empty<object?>();
    private bool _statusIsError;
    private double _offset;
    private double _target;
    private bool _animating;
    private long _lastTick;
    private bool _interactiveResize;
    private int? _resizeBucket;
    private int _lastReportedPage = -1;

    public WebtoonView()
    {
        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
        _status = Strings.Get("viewer.empty");

        // Le bitmap sono già alla larghezza in pixel del dispositivo: qui resta da
        // gestire solo lo scaling residuo, quindi basta una scala di alta qualità.
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public event EventHandler? PaneActivated;

    /// <summary>Scatta quando la tavola sotto il bordo superiore del pannello è stata disegnata davvero.</summary>
    public event EventHandler<VisiblePageEventArgs>? VisiblePageChanged;

    public int PageCount => _chapter?.Pages.Count ?? 0;

    // --- parametri configurabili dalle preferenze ---

    public double ArrowStepPixels { get; set; } = 90;

    public double WheelStepPixels { get; set; } = 110;

    public double PageStepRatio { get; set; } = 0.9;

    public double ScrollSmoothingMs { get; set; } = 55;

    public int CacheMegabytes { get; set; } = 192;

    /// <summary>Spazio fra una tavola e la successiva, in DIP. Zero = tavole unite.</summary>
    public double PageGapPixels { get; set; } = 2;

    public void ApplySettings(double arrowStep, double wheelStep, double pageStepRatio, double smoothingMs,
        int cacheMegabytes, double pageGapPixels)
    {
        ArrowStepPixels = arrowStep;
        WheelStepPixels = wheelStep;
        PageStepRatio = pageStepRatio;
        ScrollSmoothingMs = smoothingMs;
        CacheMegabytes = cacheMegabytes;
        PageGapPixels = Math.Max(0, pageGapPixels);

        if (_chapter is not null)
        {
            _layout.Update(Math.Max(1, ActualWidth), _sizes, PageGapPixels);
            ClampOffsets(ActualHeight);
            InvalidateVisual();
        }
    }

    public void SetBackground(Color color)
    {
        _backgroundBrush = Freeze(color);
        InvalidateVisual();
    }

    public void SetChapter(IComicChapter chapter, PixelSize[] sizes)
    {
        DetachStore();

        _chapter = chapter;
        _sizes = sizes;
        _status = string.Empty;
        _statusIsError = false;
        _lastReportedPage = -1;

        _layout.Update(Math.Max(1, ActualWidth), sizes, PageGapPixels);
        _offset = 0;
        _target = 0;

        _store = new ImageStore(chapter, Dispatcher, CacheMegabytes);
        _store.Changed += OnStoreChanged;

        InvalidateVisual();
    }

    public void ShowMessage(string key, params object?[] arguments)
    {
        SetStatus(key, isError: false, arguments);
    }

    public void ShowError(string key, params object?[] arguments)
    {
        SetStatus(key, isError: true, arguments);
    }

    /// <summary>Messaggio già formattato (es. eccezioni non tradotte).</summary>
    public void ShowRawError(string message)
    {
        DetachStore();

        _chapter = null;
        _sizes = Array.Empty<PixelSize>();
        _layout.Update(1, _sizes);
        _offset = 0;
        _target = 0;
        _status = message;
        _statusIsError = true;

        InvalidateVisual();
    }

    /// <summary>Ricalcola i testi dopo un cambio di lingua.</summary>
    public void ApplyLanguage()
    {
        if (_chapter is null)
        {
            _status = Strings.Format(_statusKey, _statusArgs);
            InvalidateVisual();
        }
    }

    private void SetStatus(string key, bool isError, object?[] arguments)
    {
        DetachStore();

        _chapter = null;
        _sizes = Array.Empty<PixelSize>();
        _layout.Update(1, _sizes);
        _offset = 0;
        _target = 0;

        _statusKey = key;
        _statusArgs = arguments;
        _status = Strings.Format(key, arguments);
        _statusIsError = isError;

        InvalidateVisual();
    }

    public void ScrollBy(double delta)
    {
        if (_chapter is null) return;
        SetTarget(_target + delta);
    }

    /// <summary>Posiziona la vista senza animazione (usato dai test e dalla modalità --render).</summary>
    public void SetOffsetImmediate(double offset)
    {
        if (_chapter is null) return;

        SetTarget(offset);
        _offset = _target;
        StopAnimation();
        InvalidateVisual();
    }

    /// <summary>Salta alla tavola indicata (1 = prima), con lo scorrimento morbido.</summary>
    public void JumpToPage(int page)
    {
        if (_chapter is null || _layout.Count == 0) return;

        var index = Math.Clamp(page - 1, 0, _layout.Count - 1);
        SetTarget(_layout.Top(index));
    }

    /// <summary>Come <see cref="JumpToPage"/> ma senza animazione.</summary>
    public void JumpToPageImmediate(int page)
    {
        if (_chapter is null || _layout.Count == 0) return;

        var index = Math.Clamp(page - 1, 0, _layout.Count - 1);
        SetOffsetImmediate(_layout.Top(index));
    }

    public void BeginInteractiveResize()
    {
        _interactiveResize = true;
        _resizeBucket = WidthBuckets.For(ActualWidth * DpiScale);
    }

    public void EndInteractiveResize()
    {
        _interactiveResize = false;
        _resizeBucket = null;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        double width = ActualWidth;
        double height = ActualHeight;

        drawingContext.DrawRectangle(_backgroundBrush, null, new Rect(0, 0, width, height));

        if (_chapter is null || _layout.Count == 0)
        {
            DrawStatus(drawingContext, width, height);
            return;
        }

        if (width < 1) return;
        if (_layout.PanelWidth < 0.5) _layout.Update(width, _sizes, PageGapPixels);

        int bucket = _resizeBucket ?? WidthBuckets.For(width * DpiScale);
        int total = _chapter.Pages.Count;

        int first = Math.Max(0, _layout.IndexAt(_offset) - 1);
        int last = Math.Min(total - 1, _layout.IndexAt(_offset + height) + 1);
        int topPage = _layout.IndexAt(_offset);
        bool topPageDrawn = false;

        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));

        for (int i = first; i <= last; i++)
        {
            var page = _chapter.Pages[i];
            double pageTop = _layout.Top(i) - _offset;
            double pageHeight = _layout.Height(i);

            if (pageTop >= height || pageTop + pageHeight <= 0) continue;

            bool unreadable = _store?.IsUnreadable(page.Key) ?? false;

            // pixel decodificati per DIP: dipende dalla larghezza nativa della tavola,
            // perché le tavole più strette del pannello non vengono ingrandite in decodifica.
            double nativeWidth = _sizes[i].Width > 0 ? _sizes[i].Width : 800;
            double decodedWidth = Math.Min(bucket, nativeWidth);
            double dipPerPixel = width / decodedWidth;
            double tileHeight = ImageStore.TileHeightPixels * dipPerPixel;

            int firstTile = Math.Max(0, (int)Math.Floor(-pageTop / tileHeight));
            int lastTile = Math.Max(firstTile, (int)Math.Floor((height - pageTop) / tileHeight));

            for (int tile = firstTile; tile <= lastTile; tile++)
            {
                double tileTop = pageTop + tile * tileHeight;
                var bitmap = _store?.Lookup(page.Key, bucket, tile);

                if (bitmap is null)
                {
                    var remaining = Math.Max(0, Math.Min(tileHeight, pageTop + pageHeight - tileTop));
                    drawingContext.DrawRectangle(PlaceholderBrush, null, new Rect(0, tileTop, width, remaining));

                    if (unreadable) DrawUnreadableLabel(drawingContext, page.Name, tileTop, width);
                    else if (!_interactiveResize) _store?.Request(page, bucket, tile);

                    continue;
                }

                var destination = new Rect(0, tileTop, width, bitmap.PixelHeight * dipPerPixel);
                drawingContext.DrawImage(bitmap, destination);

                if (i == topPage) topPageDrawn = true;
            }
        }

        drawingContext.Pop();

        // Scalda la tavola successiva: le tavole alte si decodificano in qualche centinaio
        // di millisecondi e senza prefetch si vedrebbe il segnaposto al cambio pagina.
        if (!_interactiveResize && _store is not null && last + 1 < total)
        {
            _store.Request(_chapter.Pages[last + 1], bucket, 0);
        }

        ReportVisiblePage(topPage, topPageDrawn, total);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);

        double oldWidth = sizeInfo.PreviousSize.Width;
        double newWidth = sizeInfo.NewSize.Width;
        if (newWidth < 1) return;

        if (_chapter is not null && oldWidth > 0 && _layout.Count == _sizes.Length && _layout.Count > 0)
        {
            var ratio = newWidth / oldWidth;
            _offset *= ratio;
            _target *= ratio;
            _layout.Update(newWidth, _sizes, PageGapPixels);
            ClampOffsets(sizeInfo.NewSize.Height);
        }

        InvalidateVisual();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (_chapter is null)
        {
            base.OnMouseWheel(e);
            return;
        }

        ScrollBy(-e.Delta / 120.0 * WheelStepPixels);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_chapter is null)
        {
            base.OnKeyDown(e);
            return;
        }

        switch (e.Key)
        {
            case Key.Up:
                ScrollBy(-ArrowStepPixels);
                e.Handled = true;
                break;

            case Key.Down:
                ScrollBy(ArrowStepPixels);
                e.Handled = true;
                break;

            case Key.PageUp:
                ScrollBy(-(ActualHeight * PageStepRatio));
                e.Handled = true;
                break;

            case Key.PageDown:
                ScrollBy(ActualHeight * PageStepRatio);
                e.Handled = true;
                break;

            case Key.Home:
                SetTarget(0);
                e.Handled = true;
                break;

            case Key.End:
                SetTarget(_layout.MaxOffset(ActualHeight));
                e.Handled = true;
                break;
        }
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        Focus();
        PaneActivated?.Invoke(this, EventArgs.Empty);
    }

    private double DpiScale => VisualTreeHelper.GetDpi(this).DpiScaleX;

    private void OnStoreChanged() => InvalidateVisual();

    private void ReportVisiblePage(int index, bool drawn, int total)
    {
        if (!drawn) return;

        int page = index + 1;
        if (page == _lastReportedPage) return;

        _lastReportedPage = page;

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
            new Action(() => VisiblePageChanged?.Invoke(this, new VisiblePageEventArgs(page, total))));
    }

    private void DetachStore()
    {
        if (_store is null) return;

        _store.Changed -= OnStoreChanged;
        _store.Dispose();
        _store = null;
    }

    private void ClampOffsets(double viewportHeight)
    {
        var max = _layout.MaxOffset(viewportHeight);
        _offset = Math.Clamp(_offset, 0, max);
        _target = Math.Clamp(_target, 0, max);
    }

    private void SetTarget(double value)
    {
        var max = _layout.MaxOffset(ActualHeight);
        _target = Math.Clamp(value, 0, max);

        if (Math.Abs(_target - _offset) < 0.2)
        {
            _offset = _target;
            StopAnimation();
            InvalidateVisual();
            return;
        }

        StartAnimation();
    }

    private void StartAnimation()
    {
        if (_animating) return;

        _animating = true;
        _lastTick = 0;
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopAnimation()
    {
        if (!_animating) return;

        _animating = false;
        CompositionTarget.Rendering -= OnFrame;
        _lastTick = 0;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        double delta = _lastTick == 0 ? 1.0 / 60.0 : (now - _lastTick) / (double)Stopwatch.Frequency;
        _lastTick = now;

        if (delta > 0.1) delta = 0.1;
        if (delta <= 0) delta = 1.0 / 120.0;

        var remaining = _target - _offset;
        if (Math.Abs(remaining) < 0.2)
        {
            _offset = _target;
            StopAnimation();
            InvalidateVisual();
            return;
        }

        var decay = Math.Max(0.005, ScrollSmoothingMs / 1000.0);
        _offset += remaining * (1 - Math.Exp(-delta / decay));
        InvalidateVisual();
    }

    /// <summary>Segnala una tavola che non è stato possibile decodificare, invece di lasciare un rettangolo vuoto.</summary>
    private void DrawUnreadableLabel(DrawingContext drawingContext, string pageName, double top, double width)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        var text = new FormattedText(Strings.Format("viewer.unreadable", pageName),
            CultureInfo.CurrentUICulture, Strings.FlowDirection,
            new Typeface("Segoe UI"), 13, StatusBrush, pixelsPerDip)
        {
            MaxTextWidth = Math.Max(120, width - 60),
            TextAlignment = TextAlignment.Center,
        };

        drawingContext.DrawText(text, new Point(Math.Max(30, (width - text.MaxTextWidth) / 2), top + 12));
    }

    private void DrawStatus(DrawingContext drawingContext, double width, double height)
    {
        if (string.IsNullOrWhiteSpace(_status)) return;

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var maxWidth = Math.Max(160, width - 80);

        var text = new FormattedText(_status, CultureInfo.CurrentUICulture, Strings.FlowDirection,
            new Typeface("Segoe UI"), 14, _statusIsError ? ErrorBrush : StatusBrush, pixelsPerDip)
        {
            MaxTextWidth = maxWidth,
            TextAlignment = TextAlignment.Center,
        };

        drawingContext.DrawText(text, new Point(Math.Max(40, (width - maxWidth) / 2),
            Math.Max(24, (height - text.Height) / 2)));
    }

    private static Brush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
