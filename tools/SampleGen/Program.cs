using System.Formats.Tar;
using System.IO.Compression;
using SkiaSharp;

// Genera una libreria di prova: due capitoli in cartella, uno in ZIP e uno in TAR.
// Uso: dotnet run --project tools/SampleGen [cartellaDiDestino]

var root = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "samples"));
var series = Path.Combine(root, "Serie Demo");

if (Directory.Exists(root))
{
    Directory.Delete(root, recursive: true);
}

Directory.CreateDirectory(series);

var chapterOne = Path.Combine(series, "Capitolo 01");
var chapterTwo = Path.Combine(series, "Capitolo 02");

WriteChapter(chapterOne, chapter: 1, pages: 6, width: 900);
WriteChapter(chapterTwo, chapter: 2, pages: 5, width: 800);

// Un capitolo con una striscia molto lunga: serve a stressare memoria e scroll.
var chapterThree = Path.Combine(series, "Capitolo 03 (striscia lunga)");
Directory.CreateDirectory(chapterThree);
File.WriteAllBytes(Path.Combine(chapterThree, "tavola 01.webp"), RenderStrip(3, 1, 900, 9000, "striscia unica"));

var zipPath = Path.Combine(root, "Capitolo 01.zip");
ZipFile.CreateFromDirectory(chapterOne, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);

var tarPath = Path.Combine(root, "Capitolo 01.tar");
TarFile.CreateFromDirectory(chapterOne, tarPath, includeBaseDirectory: false);

Console.WriteLine($"Campioni creati in: {root}");
Console.WriteLine($"  {chapterOne}");
Console.WriteLine($"  {chapterTwo}");
Console.WriteLine($"  {chapterThree}");
Console.WriteLine($"  {zipPath}");
Console.WriteLine($"  {tarPath}");

static void WriteChapter(string directory, int chapter, int pages, int width)
{
    Directory.CreateDirectory(directory);

    for (var page = 1; page <= pages; page++)
    {
        var path = Path.Combine(directory, $"tavola {page:00}.webp");
        File.WriteAllBytes(path, RenderStrip(chapter, page, width, 2400, null));
    }
}

static byte[] RenderStrip(int chapter, int page, int width, int height, string? label)
{
    using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));

    using (var canvas = new SKCanvas(bitmap))
    {
        var hue = (chapter * 47 + page * 13) % 360;
        using var background = new SKPaint { Color = SKColor.FromHsl(hue, 12, 96) };
        canvas.Clear(background.Color);

        using var ink = new SKPaint { Color = new SKColor(32, 32, 40), IsAntialias = true, StrokeWidth = 3, Style = SKPaintStyle.Stroke };
        using var fill = new SKPaint { Color = SKColor.FromHsl(hue, 35, 82), IsAntialias = true };
        using var typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        using var font = new SKFont(typeface, Math.Max(36, width / 9));

        var random = new Random(chapter * 1000 + page);
        var top = 40f;

        while (top < height - 260)
        {
            var panelHeight = 220 + random.Next(0, 260);
            var panel = new SKRect(40, top, width - 40, Math.Min(height - 40, top + panelHeight));

            canvas.DrawRoundRect(panel, 18, 18, fill);
            canvas.DrawRoundRect(panel, 18, 18, ink);

            var bubble = new SKRect(panel.Left + 60, panel.Top + 40, panel.Left + 60 + (width * 0.45f), panel.Top + 150);
            using var bubblePaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
            canvas.DrawRoundRect(bubble, 24, 24, bubblePaint);
            canvas.DrawRoundRect(bubble, 24, 24, ink);

            var text = label ?? $"Capitolo {chapter} - tavola {page}";
            using var textPaint = new SKPaint { Color = new SKColor(40, 40, 50), IsAntialias = true };
            canvas.DrawText($"{text}", bubble.Left + 18, bubble.Top + 58, SKTextAlign.Left, font, textPaint);

            top = panel.Bottom + 40;
        }

        // Riga verticale continua: aiuta a vedere subito se lo scroll si blocca ai confini.
        using var rulePaint = new SKPaint { Color = SKColor.FromHsl(hue, 60, 55), StrokeWidth = 4 };
        canvas.DrawLine(width - 22, 0, width - 22, height, rulePaint);

        using var labelFont = new SKFont(typeface, 28);
        using var smallPaint = new SKPaint { Color = new SKColor(70, 70, 80), IsAntialias = true };
        canvas.DrawText($"{chapter}/{page}", 20, height - 18, SKTextAlign.Left, labelFont, smallPaint);
        canvas.DrawText($"altezza {height}px", width - 20, height - 18, SKTextAlign.Right, labelFont, smallPaint);
    }

    using var image = SKImage.FromBitmap(bitmap);
    using var data = image.Encode(SKEncodedImageFormat.Webp, 86);
    return data.ToArray();
}
