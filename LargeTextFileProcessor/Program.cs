
Console.Write("Enter file path: ");
var filePath = Console.ReadLine();

Console.Write("Enter target size in GB (max 100): ");

if (int.TryParse(Console.ReadLine(), out int sizeGB) && sizeGB <= 100)
{
	var generator = new TestFileGenerator.TestFileGenerator();
	try
	{
		await generator.GenerateTestFileAsync(filePath!, sizeGB * 1024L * 1024L * 1024L);
	}
	catch (Exception ex)
	{
		Console.WriteLine($"Error: {ex.GetBaseException().Message}");
		Environment.Exit(1);
	}

	Console.WriteLine("File generated successfully!");
}

Console.WriteLine("Press any key to exit.");
Console.ReadKey();
