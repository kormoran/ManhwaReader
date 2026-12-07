namespace ManhwaReader.Core.Comics;

/// <summary>Una tavola del capitolo, identificata da una chiave stabile all'interno del capitolo.</summary>
public sealed record ComicPage(int Index, string Key, string Name);
