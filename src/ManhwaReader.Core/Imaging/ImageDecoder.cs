using SkiaSharp;

namespace ManhwaReader.Core.Imaging;

/// <summary>Decodifica una tavola (WebP, JPEG, PNG).</summary>
public static class ImageDecoder
{
    /// <summary>Oltre questa soglia l'immagine è considerata patologica e viene scartata.</summary>
    public const long MaxPixels = 512L * 1024 * 1024;

    private static readonly SKSamplingOptions DownscaleSampling =
        new(SKCubicResampler.Mitchell);

    /// <summary>
    /// Decodifica alla dimensione nativa. Non si chiede mai a SKCodec di ridimensionare:
    /// per i JPEG quel percorso fallisce per fattori arbitrari e restituisce null.
    /// </summary>
    public static SKBitmap? DecodeNative(Stream stream)
    {
        try
        {
            using var data = SKData.Create(stream);
            if (data is null || data.Size == 0) return null;

            using var codec = SKCodec.Create(data);
            if (codec is null) return null;

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0) return null;
            if ((long)info.Width * info.Height > MaxPixels) return null;

            var target = new SKImageInfo(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            return SKBitmap.Decode(codec, target);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Decodifica riducendo a <paramref name="targetWidth"/> se l'immagine è più larga.</summary>
    public static SKBitmap? Decode(Stream stream, int targetWidth)
    {
        var native = DecodeNative(stream);
        if (native is null) return null;

        if (targetWidth <= 0 || native.Width <= targetWidth) return native;

        try
        {
            var scale = (double)targetWidth / native.Width;
            var info = new SKImageInfo(
                Math.Max(1, (int)Math.Round(native.Width * scale)),
                Math.Max(1, (int)Math.Round(native.Height * scale)),
                SKColorType.Bgra8888, SKAlphaType.Premul);

            var resized = native.Resize(info, DownscaleSampling);
            native.Dispose();
            return resized;
        }
        catch
        {
            native.Dispose();
            return null;
        }
    }
}
