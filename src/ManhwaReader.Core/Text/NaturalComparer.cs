namespace ManhwaReader.Core.Text;

/// <summary>
/// Ordina i nomi come farebbe una persona: "tavola 2" prima di "tavola 10".
/// Confronto senza distinzione fra maiuscole e minuscole, numeri per valore.
/// </summary>
public sealed class NaturalComparer : IComparer<string>
{
    public static readonly NaturalComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            bool digitX = char.IsAsciiDigit(x[i]);
            bool digitY = char.IsAsciiDigit(y[j]);

            if (digitX && digitY)
            {
                int startX = i, startY = j;
                while (i < x.Length && char.IsAsciiDigit(x[i])) i++;
                while (j < y.Length && char.IsAsciiDigit(y[j])) j++;

                var spanX = x.AsSpan(startX, i - startX);
                var spanY = y.AsSpan(startY, j - startY);
                var trimmedX = spanX.TrimStart('0');
                var trimmedY = spanY.TrimStart('0');

                if (trimmedX.Length != trimmedY.Length) return trimmedX.Length.CompareTo(trimmedY.Length);

                int numeric = trimmedX.SequenceCompareTo(trimmedY);
                if (numeric != 0) return numeric;

                // 5 e 05 valgono lo stesso: vince chi ha meno zeri iniziali.
                if (spanX.Length != spanY.Length) return spanX.Length.CompareTo(spanY.Length);
            }
            else
            {
                char cx = char.ToUpperInvariant(x[i]);
                char cy = char.ToUpperInvariant(y[j]);
                if (cx != cy) return cx.CompareTo(cy);
                i++;
                j++;
            }
        }

        int restX = x.Length - i;
        int restY = y.Length - j;
        if (restX != restY) return restX < restY ? -1 : 1;

        return string.CompareOrdinal(x, y);
    }
}
