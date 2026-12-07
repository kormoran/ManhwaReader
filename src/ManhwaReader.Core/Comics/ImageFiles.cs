namespace ManhwaReader.Core.Comics;

public static class ImageFiles
{
    private static readonly HashSet<string> KnownExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".webp", ".jpg", ".jpeg", ".png",
    };

    public static bool IsImage(string fileNameOrPath) => KnownExtensions.Contains(Path.GetExtension(fileNameOrPath));

    /// <summary>File di servizio creati da sistemi operativi e archivi compressi.</summary>
    public static bool IsJunk(string relativePath)
    {
        var path = relativePath.Replace('\\', '/');
        if (path.Contains("__MACOSX/", StringComparison.OrdinalIgnoreCase)) return true;

        foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part[0] == '.') return true;
            if (part.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)) return true;
            if (part.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }
}
