using System.Diagnostics;
using ManhwaReader.Core.Comics;
using ManhwaReader.Core.Imaging;
using ManhwaReader.Core.Layout;
using ManhwaReader.Core.Text;

// Verifica senza interfaccia: apertura capitoli (cartella, ZIP, TAR), decodifica WebP,
// ordinamento naturale e matematica del layout. Esce con codice 1 al primo errore.
// Uso: dotnet run --project tools/SmokeTest [cartellaSamples]
//      dotnet run --project tools/SmokeTest -- --inspect <cartella|archivio>

if (args.Length >= 2 && args[0] == "--extract")
{
    var extracted = ArchiveExtractor.Extract(args[1]);
    var count = Directory.GetFiles(extracted, "*", SearchOption.AllDirectories).Length;
    Console.WriteLine($"estratto in {extracted}: {count} file");
    return 0;
}

if (args.Length >= 2 && args[0] == "--inspect")
{
    var bucket = args.Length >= 3 && int.TryParse(args[2], out var parsed) ? parsed : 1280;
    return Inspect(args[1], bucket);
}

var root = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "samples"));
var failures = 0;

void Check(bool condition, string description)
{
    if (condition)
    {
        Console.WriteLine($"  ok   {description}");
        return;
    }

    failures++;
    Console.WriteLine($"  FAIL {description}");
}

Console.WriteLine($"Campioni: {root}");
Console.WriteLine($"Cache estrazione: {Environment.GetEnvironmentVariable("MANHWA_CACHE") ?? "(predefinita)"}");

// --- ordinamento naturale ---
Console.WriteLine("Ordinamento:");
var names = new List<string> { "tavola 10.webp", "tavola 2.webp", "Tavola 1.webp", "tavola 02b.webp" };
names.Sort(NaturalComparer.Instance);
Console.WriteLine("  " + string.Join(", ", names));
Check(names[0] == "Tavola 1.webp", "la tavola 1 viene prima");
Check(names[1] == "tavola 2.webp", "la tavola 2 precede la 10");
Check(names[^1] == "tavola 10.webp", "la tavola 10 è ultima");

// --- apertura capitoli ---
var chapterFolder = Path.Combine(root, "Serie Demo", "Capitolo 01");
var zip = Path.Combine(root, "Capitolo 01.zip");
var tar = Path.Combine(root, "Capitolo 01.tar");
var longStrip = Path.Combine(root, "Serie Demo", "Capitolo 03 (striscia lunga)");

var cases = new (string Label, string Path, int ExpectedPages)[]
{
    ("cartella", chapterFolder, 6),
    ("zip", zip, 6),
    ("tar", tar, 6),
    ("striscia lunga", longStrip, 1),
};

foreach (var testCase in cases)
{
    Console.WriteLine($"Capitolo {testCase.Label}: {testCase.Path}");

    try
    {
        using var chapter = ChapterFactory.Open(testCase.Path);
        Check(chapter.Pages.Count == testCase.ExpectedPages,
            $"tavole attese {testCase.ExpectedPages}, trovate {chapter.Pages.Count}");
        Check(chapter.Pages.Count > 0 && chapter.Pages[0].Name.Contains("tavola"),
            $"prima tavola: {chapter.Pages.FirstOrDefault()?.Name}");

        var sizes = ChapterProbe.ReadSizes(chapter);
        Check(sizes.All(size => size.IsValid), "tutte le tavole hanno dimensioni valide");

        using var stream = chapter.OpenPage(chapter.Pages[0]);
        using var bitmap = ImageDecoder.Decode(stream, 1024);
        Check(bitmap is not null && bitmap.Width is > 0 and <= 1024,
            $"decodifica a 1024px: {bitmap?.Width}x{bitmap?.Height}");

        var layout = new ChapterLayout();
        layout.Update(900, sizes);
        var totalAt900 = layout.TotalHeight;
        var gapless = true;
        for (var i = 1; i < layout.Count; i++)
        {
            if (Math.Abs(layout.Top(i) - (layout.Top(i - 1) + layout.Height(i - 1))) > 0.001) gapless = false;
        }

        Check(gapless, "nessuno spazio fra una tavola e la successiva");

        var firstVisible = layout.VisibleRange(0, 800);
        Check(firstVisible.First == 0 && firstVisible.Last >= 0, "intervallo visibile all'inizio");

        layout.Update(900, sizes, 2);
        Check(layout.Count < 2 || Math.Abs((layout.Top(1) - layout.Top(0)) - (layout.Height(0) + 2)) < 0.001,
            "con spazio di 2 px la distanza fra due tavole è altezza + 2");

        layout.Update(900, sizes);
        Check(Math.Abs(layout.TotalHeight - totalAt900) < 0.001, "con spazio 0 le tavole tornano unite");

        layout.Update(1200, sizes);
        var ratio = layout.TotalHeight / totalAt900;
        Check(Math.Abs(ratio - 1200.0 / 900.0) < 0.001,
            $"raddoppiando la larghezza del pannello l'altezza scala come previsto (x{ratio:0.###})");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"  FAIL eccezione: {ex.GetType().Name}: {ex.Message}");
    }
}

Console.WriteLine(failures == 0 ? "TUTTO OK" : $"{failures} VERIFICHE FALLITE");
return failures == 0 ? 0 : 1;

static int Inspect(string path, int bucket)
{
    var stopwatch = Stopwatch.StartNew();

    using var chapter = ChapterFactory.Open(path);
    Console.WriteLine($"aperto in {stopwatch.ElapsedMilliseconds} ms: {chapter.Pages.Count} pagine, titolo \"{chapter.Title}\", tipo {chapter.GetType().Name}");

    for (var i = 0; i < Math.Min(10, chapter.Pages.Count); i++)
    {
        Console.WriteLine($"  {i,4}: {chapter.Pages[i].Name}");
    }

    stopwatch.Restart();
    var sizes = ChapterProbe.ReadSizes(chapter);
    Console.WriteLine($"dimensioni lette in {stopwatch.ElapsedMilliseconds} ms");

    for (var i = 0; i < Math.Min(20, sizes.Length); i++)
    {
        Console.WriteLine($"  {i,4}: {sizes[i].Width}x{sizes[i].Height}");
    }

    var invalid = sizes.Count(size => !size.IsValid);
    Console.WriteLine($"dimensioni non valide: {invalid}");

    var checks = new[] { 0, 5, 8, 9, 10, 11, 12, sizes.Length - 1 }
        .Where(i => i >= 0 && i < chapter.Pages.Count)
        .Distinct();

    foreach (var index in checks)
    {
        stopwatch.Restart();
        string result;

        try
        {
            using var stream = chapter.OpenPage(chapter.Pages[index]);
            using var bitmap = ImageDecoder.Decode(stream, bucket);
            result = bitmap is null ? "NULL" : $"{bitmap.Width}x{bitmap.Height}";
        }
        catch (Exception ex)
        {
            result = $"{ex.GetType().Name}: {ex.Message}";
        }

        Console.WriteLine($"decodifica {index} ({chapter.Pages[index].Name}) bucket={bucket} -> {result} in {stopwatch.ElapsedMilliseconds} ms, managed={GC.GetTotalMemory(false) / (1024 * 1024)}MB, working={Environment.WorkingSet / (1024 * 1024)}MB");
    }

    return 0;
}
