namespace ManhwaReader.App.Imaging;

/// <summary>
/// Arrotonda la larghezza richiesta al "gradino" superiore: così trascinare la divisione
/// non fa ripartire la decodifica a ogni pixel, ma solo quando serve davvero più dettaglio.
/// </summary>
internal static class WidthBuckets
{
    private static readonly int[] Buckets =
    {
        320, 480, 640, 800, 960, 1120, 1280, 1440, 1600, 1920,
        2240, 2560, 2880, 3200, 3840, 4480, 5120, 6144, 7680,
    };

    public static int For(double devicePixels)
    {
        int pixels = Math.Max(1, (int)Math.Ceiling(devicePixels));

        foreach (var bucket in Buckets)
        {
            if (bucket >= pixels) return bucket;
        }

        return Buckets[^1];
    }
}
