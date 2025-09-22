using Sorter;

Console.WriteLine("Large File External Merge Sort");
Console.WriteLine("==============================\n");

string inputFile, outputFile;
long maxMemoryMB;

Console.Write("Enter input file path: ");
inputFile = Console.ReadLine();

Console.Write("Enter output file path: ");
outputFile = Console.ReadLine();

Console.Write("Max memory to use in MB (default 512): ");
if (!long.TryParse(Console.ReadLine(), out maxMemoryMB))
{
    maxMemoryMB = 512;
}

if (!File.Exists(inputFile))
{
    Console.WriteLine($"Error: Input file '{inputFile}' not found!");
    return;
}

var fileInfo = new FileInfo(inputFile);
Console.WriteLine($"\nInput file: {inputFile}");
Console.WriteLine($"File size: {fileInfo.Length / (1024.0 * 1024.0 * 1024.0):F3} GB");
Console.WriteLine($"Starting sort operation...\n");

using var sorter = new ExternalMergeSort(maxMemoryMB);

try
{
    await sorter.SortFileAsync(inputFile, outputFile!);
    Console.WriteLine("\nSort completed successfully!");
}
catch (Exception ex)
{
    Console.WriteLine($"\nError during sorting: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}