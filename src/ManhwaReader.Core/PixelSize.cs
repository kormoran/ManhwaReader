namespace ManhwaReader.Core;

/// <summary>Dimensioni in pixel di una tavola.</summary>
public readonly record struct PixelSize(int Width, int Height)
{
    public bool IsValid => Width > 0 && Height > 0;
}
