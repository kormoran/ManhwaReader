using SkiaSharp;

namespace ManhwaReader.Core.Imaging;

/// <summary>Legge solo l'intestazione dell'immagine per conoscere le dimensioni.</summary>
public static class ImageProbe
{
    public static PixelSize? TryRead(Stream stream)
    {
        try
        {
            using var data = SKData.Create(stream);
            if (data is null || data.Size == 0) return null;

            using var codec = SKCodec.Create(data);
            if (codec is null) return null;

            var info = codec.Info;
            return info.Width > 0 && info.Height > 0 ? new PixelSize(info.Width, info.Height) : null;
        }
        catch
        {
            return null;
        }
    }
}
