using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace Sorter;

public class ExternalMergeSort : IDisposable
{
    private readonly string workingDirectory;
    private readonly long maxMemoryBytes;
    private readonly int degreeOfParallelism;
    private long totalLinesProcessed = 0;
    private readonly object statsLock = new();

    public ExternalMergeSort(long maxMemoryMB = 512)
    {
        workingDirectory =  Path.Combine(Path.GetTempPath(), $"sort_{Guid.NewGuid():N}");
        Directory.CreateDirectory(workingDirectory);

        maxMemoryBytes = maxMemoryMB * 1024 * 1024;
        degreeOfParallelism = Environment.ProcessorCount;

        Console.WriteLine($"Working directory: {workingDirectory}");
        Console.WriteLine($"Max memory: {maxMemoryMB} MB");
        Console.WriteLine($"Parallel threads: {degreeOfParallelism}");
    }

    public async Task SortFileAsync(string inputFile, string outputFile)
    {
        var stopwatch = Stopwatch.StartNew();

        Console.WriteLine("\n=== Phase 1: Splitting and sorting chunks ===");
        var chunkFiles = await SplitAndSortChunksAsync(inputFile);

        Console.WriteLine($"\n=== Phase 2: Merging {chunkFiles.Count} sorted chunks ===");
        await MergeSortedFilesAsync(chunkFiles, outputFile);

        // Cleanup
        Console.WriteLine("\n=== Phase 3: Cleanup ===");
        CleanupTempFiles();

        stopwatch.Stop();

        var fileInfo = new FileInfo(outputFile);

        Console.WriteLine($"\n=== Sorting Completed ===");
        Console.WriteLine($"Output file: {outputFile}");
        Console.WriteLine($"File size: {fileInfo.Length / (1024.0 * 1024.0 * 1024.0):F3} GB");
        Console.WriteLine($"Total lines: {totalLinesProcessed:N0}");
        Console.WriteLine($"Total time: {stopwatch.Elapsed}");
        Console.WriteLine($"Throughput: {fileInfo.Length / stopwatch.Elapsed.TotalSeconds / (1024 * 1024):F2} MB/s");
    }

    private async Task<List<string>> SplitAndSortChunksAsync(string inputFile)
    {
        var chunkFiles = new ConcurrentBag<string>();
        var fileSize = new FileInfo(inputFile).Length;
        var processedBytes = 0L;

        using (var fileStream = new FileStream(inputFile, FileMode.Open, FileAccess.Read,
            FileShare.Read, bufferSize: 4096, useAsync: true))
        using (var reader = new StreamReader(fileStream, Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true, bufferSize: 65536))
        {
            var tasks = new List<Task>();
            var semaphore = new SemaphoreSlim(degreeOfParallelism);
            var chunkNumber = 0;

            while (!reader.EndOfStream)
            {
                var chunk = new List<LineData>();
                long chunkBytes = 0;

                // Read lines until chunk reaches memory limit
                while (!reader.EndOfStream && chunkBytes < maxMemoryBytes)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var lineData = LineData.Parse(line);
                    var lineBytes = Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;

                    if (lineData is not null)
                    {
                        chunk.Add(lineData);
                        chunkBytes += lineBytes;
                    }

                    processedBytes += lineBytes;
                }

                if (chunk.Count > 0)
                {
                    var currentChunkNumber = Interlocked.Increment(ref chunkNumber);
                    var chunkToSort = chunk;

                    await semaphore.WaitAsync();

                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            var sortedFile = await SortAndSaveChunkAsync(chunkToSort, currentChunkNumber);
                            chunkFiles.Add(sortedFile);

                            lock (statsLock)
                            {
                                totalLinesProcessed += chunkToSort.Count;
                                var progress = (double)processedBytes / fileSize * 100;
                                Console.Write($"\rChunks processed: {currentChunkNumber} | " +
                                            $"Progress: {progress:F1}% | Lines: {totalLinesProcessed:N0}");
                            }
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }));
                }
            }

            await Task.WhenAll(tasks);
        }

        Console.WriteLine(); // New line after progress
        return chunkFiles.ToList();
    }

    private async Task<string> SortAndSaveChunkAsync(List<LineData> chunk, int chunkNumber)
    {
        // Parallel sort for large chunks
        if (chunk.Count > 10000)
        {
            ParallelSort(chunk);
        }
        else
        {
            chunk.Sort();
        }

        var chunkFile = Path.Combine(workingDirectory, $"chunk_{chunkNumber:D6}.tmp");

        using (var writer = new StreamWriter(chunkFile, false, Encoding.UTF8, 65536))
        {
            var sb = new StringBuilder(chunk.Count * 50);

            foreach (var line in chunk)
            {
                sb.AppendLine(line.OriginalLine);

                if (sb.Length > 65536) // Write in batches
                {
                    await writer.WriteAsync(sb.ToString());
                    sb.Clear();
                }
            }

            if (sb.Length > 0)
            {
                await writer.WriteAsync(sb.ToString());
            }
        }

        return chunkFile;
    }

    private void ParallelSort(List<LineData> data)
    {
        if (data.Count < 10000)
        {
            data.Sort();
            return;
        }

        // Parallel quicksort implementation
        ParallelQuickSort(data, 0, data.Count - 1);
    }

    private void ParallelQuickSort(List<LineData> data, int left, int right, int depth = 0)
    {
        if (left >= right)
            return;

        int pivot = Partition(data, left, right);

        // Use parallel execution only for large enough segments and limited depth
        if (right - left > 1000 && depth < 4)
        {
            Parallel.Invoke(
                () => ParallelQuickSort(data, left, pivot - 1, depth + 1),
                () => ParallelQuickSort(data, pivot + 1, right, depth + 1)
            );
        }
        else
        {
            ParallelQuickSort(data, left, pivot - 1, depth + 1);
            ParallelQuickSort(data, pivot + 1, right, depth + 1);
        }
    }

    private static int Partition(List<LineData> data, int left, int right)
    {
        var pivot = data[right];
        int i = left - 1;

        for (int j = left; j < right; j++)
        {
            if (data[j].CompareTo(pivot) <= 0)
            {
                i++;
                (data[j], data[i]) = (data[i], data[j]);
            }
        }

        (data[right], data[i + 1]) = (data[i + 1], data[right]);
        return i + 1;
    }

    private async Task MergeSortedFilesAsync(List<string> sortedFiles, string outputFile)
    {
        if (sortedFiles.Count == 0)
            return;

        // K-way merge using priority queue
        var pq = new SortedSet<(LineData data, int fileIndex, StreamReader reader)>(
            Comparer<(LineData data, int fileIndex, StreamReader reader)>.Create((a, b) =>
            {
                int cmp = a.data.CompareTo(b.data);
                return cmp != 0 ? cmp : a.fileIndex.CompareTo(b.fileIndex);
            }));

        var readers = new List<StreamReader>();

        try
        {
            // Initialize readers and priority queue
            for (int i = 0; i < sortedFiles.Count; i++)
            {
                var reader = new StreamReader(sortedFiles[i], Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: true, bufferSize: 65536);
                readers.Add(reader);

                var line = await reader.ReadLineAsync();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    var lineData = LineData.Parse(line);
                    if (lineData != null)
                    {
                        pq.Add((lineData, i, reader));
                    }
                }
            }

            long mergedLines = 0;
            using (var writer = new StreamWriter(outputFile, false, Encoding.UTF8, 65536))
            {
                var sb = new StringBuilder(65536);

                while (pq.Count > 0)
                {
                    var min = pq.Min;
                    pq.Remove(min);

                    sb.AppendLine(min.data.OriginalLine);
                    mergedLines++;

                    // Write buffer when it's full
                    if (sb.Length > 65536)
                    {
                        await writer.WriteAsync(sb.ToString());
                        sb.Clear();

                        if (mergedLines % 10000 == 0)
                        {
                            Console.Write($"\rMerged lines: {mergedLines:N0} / {totalLinesProcessed:N0}");
                        }
                    }

                    // Read next line from the same file
                    var nextLine = await min.reader.ReadLineAsync();
                    if (!string.IsNullOrWhiteSpace(nextLine))
                    {
                        var nextData = LineData.Parse(nextLine);
                        if (nextData != null)
                        {
                            pq.Add((nextData, min.fileIndex, min.reader));
                        }
                    }
                }

                // Write remaining buffer
                if (sb.Length > 0)
                {
                    await writer.WriteAsync(sb.ToString());
                }

                Console.WriteLine($"\rMerged lines: {mergedLines:N0} / {totalLinesProcessed:N0}");
            }
        }
        finally
        {
            // Close all readers
            foreach (var reader in readers)
            {
                reader?.Dispose();
            }
        }
    }

    private void CleanupTempFiles()
    {
        try
        {
            if (Directory.Exists(workingDirectory))
            {
                Directory.Delete(workingDirectory, true);
                Console.WriteLine("Temporary files cleaned up successfully.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to cleanup temp files: {ex.Message}");
        }
    }

    public void Dispose() => CleanupTempFiles();
}
