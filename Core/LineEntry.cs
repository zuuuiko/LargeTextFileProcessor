namespace Core;

public record struct LineEntry(int NumberPart, string StringPart) : IComparable<LineEntry>
{
    public readonly int CompareTo(LineEntry other)
    {
        int stringComparison = string.Compare(StringPart, other.StringPart, StringComparison.Ordinal);
        return stringComparison != 0 ? stringComparison : NumberPart.CompareTo(other.NumberPart);
    }

    public override readonly string ToString() => $"{NumberPart}. {StringPart}";
}
