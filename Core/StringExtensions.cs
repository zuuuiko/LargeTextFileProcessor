namespace Core;

public static class StringExtensions
{
    public static LineEntry ToLineEntry(this string str)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nameof(str));

        var parts = str.Split(". ", 2);

        if (parts.Length != 2 || !int.TryParse(parts[0], out int numberPart))
        {
            throw new FormatException("Input string is not in the correct format '<Number>. <String>'.");
        }

        return new LineEntry(numberPart, parts[1]);
    }
}
