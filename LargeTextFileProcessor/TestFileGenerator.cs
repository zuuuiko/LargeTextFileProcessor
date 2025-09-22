using System.Diagnostics;
using System.Text;

namespace TestFileGenerator;

public class TestFileGenerator
{
    private static readonly string[] _fooBarStrings =
    [
        "Apple",
        "Banana is yellow",
        "Cherry is the best",
        "Something something something",
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit.",
        "Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.",
        "Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat.",
        "Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur.",
        "Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.",
        "The quick brown fox jumps over the lazy dog.",
        "To be, or not to be, that is the question.",
        "All that glitters is not gold.",
        "A journey of a thousand miles begins with a single step.",
        "Pack my box with five dozen liquor jugs.",
        "How vexingly quick daft zebras jump!",
        "Bright vixens jump; dozy fowl quack.",
        "Jackdaws love my big sphinx of quartz.",
        "The five boxing wizards jump quickly.",
        "Sphinx of black quartz, judge my vow.",
        "Waltz, bad nymph, for quick jigs vex.",
        "Glib jocks quiz nymph to vex dwarf.",
        "Jived fox nymph grabs quick waltz.",
    ];
    private static readonly Random _random = new();

    public async Task GenerateTestFileAsync(string filePath, long fileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(Path.GetFileName(filePath)))
        {
            throw new ArgumentException("File path must contain a valid file name.", nameof(filePath));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fileSizeBytes, nameof(fileSizeBytes));

        Console.WriteLine($"Generating test file: {filePath}");

        var stopwatch = Stopwatch.StartNew();
        long currentSize = 0;
        int lineNumber = 0;
        double nextOutputTime = 1;

        using var writer = new StreamWriter(filePath, append: false, Encoding.UTF8, bufferSize: 1024 * 1024);

        while (currentSize < fileSizeBytes)
        {
            string line = GenerateRandomLine();
            var lineBytes = Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;

            if (currentSize + lineBytes > fileSizeBytes)
            {
                break;
            }

            await writer.WriteLineAsync(line);
            currentSize += lineBytes;
            lineNumber++;

            if (stopwatch.Elapsed.TotalSeconds >= nextOutputTime)
            {
                Console.Write($"\rGenerated {(double)currentSize / fileSizeBytes * 100:F1}%");
                nextOutputTime += 1;
            }
        }

        stopwatch.Stop();

        Console.WriteLine($"File generation completed:");
        Console.WriteLine($"  Lines: {lineNumber}");
        Console.WriteLine($"  Size: {currentSize / (1024.0 * 1024.0):F2} MB");
        Console.WriteLine($"  Time: {stopwatch.Elapsed}");
    }

    private string GenerateRandomLine()
    {
        var numberPart = _random.Next(1, 1000000);
        var stringPart = _fooBarStrings[_random.Next(_fooBarStrings.Length)];

        if (_random.NextDouble() < 0.1)
        {
            stringPart += $" dif string {_random.Next(1, 1000)}";
        }
        return $"{numberPart}. {stringPart}";
    }

}

