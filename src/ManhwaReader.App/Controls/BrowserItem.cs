namespace ManhwaReader.App.Controls;

public enum BrowserItemKind
{
    Parent,
    Directory,
    Archive,
    Drive,
}

public sealed class BrowserItem
{
    public required BrowserItemKind Kind { get; init; }

    public required string Name { get; init; }

    public string Path { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string Glyph { get; init; } = string.Empty;
}
