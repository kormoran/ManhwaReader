namespace ManhwaReader.Core.Layout;

/// <summary>
/// Dispone le tavole una sotto l'altra, senza spazi né scatti: ogni tavola è scalata in modo
/// da riempire esattamente la larghezza del pannello, quindi l'altezza dipende dalla larghezza.
/// </summary>
public sealed class ChapterLayout
{
    private const int FallbackWidth = 800;
    private const int FallbackHeight = 1200;

    private double[] _tops = Array.Empty<double>();
    private double[] _heights = Array.Empty<double>();

    public double PanelWidth { get; private set; }

    public double TotalHeight { get; private set; }

    public int Count => _tops.Length;

    public void Update(double panelWidth, IReadOnlyList<PixelSize> sizes, double pageGap = 0)
    {
        PanelWidth = Math.Max(1, panelWidth);
        var gap = Math.Max(0, pageGap);

        if (_tops.Length != sizes.Count)
        {
            _tops = new double[sizes.Count];
            _heights = new double[sizes.Count];
        }

        double y = 0;
        for (int i = 0; i < sizes.Count; i++)
        {
            if (i > 0) y += gap;

            var width = sizes[i].Width > 0 ? sizes[i].Width : FallbackWidth;
            var height = sizes[i].Height > 0 ? sizes[i].Height : FallbackHeight;
            var scaledHeight = height * (PanelWidth / width);

            _tops[i] = y;
            _heights[i] = scaledHeight;
            y += scaledHeight;
        }

        TotalHeight = y;
    }

    public double Top(int index) => _tops[index];

    public double Height(int index) => _heights[index];

    public double MaxOffset(double viewportHeight) =>
        Math.Max(0, TotalHeight - Math.Max(0, viewportHeight));

    /// <summary>Indice della tavola che contiene la coordinata verticale indicata.</summary>
    public int IndexAt(double y)
    {
        int last = _tops.Length - 1;
        if (last < 0) return 0;
        if (y <= _tops[0]) return 0;

        int low = 0, high = last;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (_tops[middle] <= y) low = middle;
            else high = middle - 1;
        }

        return low;
    }

    /// <summary>Intervallo di tavole che tocca la finestra verticale indicata.</summary>
    public (int First, int Last) VisibleRange(double offset, double viewportHeight)
    {
        if (_tops.Length == 0) return (0, -1);

        int first = IndexAt(offset);
        int last = IndexAt(offset + Math.Max(0, viewportHeight));
        return (first, Math.Min(last, _tops.Length - 1));
    }
}
