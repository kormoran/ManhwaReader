namespace ManhwaReader.Core;

/// <summary>
/// Errore "parlante" del core: porta una chiave di traduzione e i suoi argomenti,
/// così il livello UI può mostrarlo nella lingua scelta dall'utente.
/// </summary>
public sealed class ComicException : Exception
{
    public ComicException(string key, params object?[] arguments)
        : base(key)
    {
        Key = key;
        Arguments = arguments;
    }

    public string Key { get; }

    public object?[] Arguments { get; }
}
