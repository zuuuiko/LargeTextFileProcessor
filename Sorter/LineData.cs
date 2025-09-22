namespace Sorter;

public class LineData : IComparable<LineData>
{
    public int Number { get; set; }
    public string? Text { get; set; }
    public string? OriginalLine { get; set; }

    public int CompareTo(LineData? other)
    {
        if (other == null) return 1;

        // First compare by text (alphabetically)
        int textComparison = string.Compare(Text, other.Text, StringComparison.Ordinal);
        if (textComparison != 0)
            return textComparison;

        // If texts are equal, compare by number
        return Number.CompareTo(other.Number);
    }

    public static LineData Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null!;

        int dotIndex = line.IndexOf('.');
        if (dotIndex <= 0)
            return null!;

        if (!int.TryParse(line.Substring(0, dotIndex), out int number))
            return null!;

        string text = line.Substring(dotIndex + 1).TrimStart();

        return new LineData
        {
            Number = number,
            Text = text,
            OriginalLine = line
        };
    }
}
