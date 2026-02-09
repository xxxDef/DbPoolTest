using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DbPoolTest.Data;
using DbPoolTest.Models;
using DbPoolTest.Services;

namespace DbPoolTest
{
    public class PerformanceTest
    {
        private readonly Writer _writer;
        private const int BatchSize = 100;
        private const int TotalRecords = 10000000;

        public PerformanceTest(Writer writer)
        {
            _writer = writer;
        }

        public async Task RunAsync(CancellationToken ct)
        {
            // warming:
            var warmupBatches = GenerateBatches(10, 10);
            await _writer.Write(warmupBatches, ct);
            
            Console.WriteLine("Starting DbContextPool performance test...");
            Console.WriteLine($"Total records: {TotalRecords}");
            Console.WriteLine($"Batch size: {BatchSize}");
            Console.WriteLine($"Parallelism: 10 concurrent operations\n");

            var stopwatch = Stopwatch.StartNew();

            try
            {
                var batches = GenerateBatches(TotalRecords, BatchSize);
                await _writer.Write(batches, ct);

                stopwatch.Stop();

                Console.WriteLine("\nTest completed successfully!");
                Console.WriteLine($"Total time: {stopwatch.Elapsed.TotalSeconds:F2} sec");
                Console.WriteLine($"Records per second: {TotalRecords / stopwatch.Elapsed.TotalSeconds:F0}");
                Debug.WriteLine("\nTest completed successfully!");
                Debug.WriteLine($"Total time: {stopwatch.Elapsed.TotalSeconds:F2} sec");
                Debug.WriteLine($"Records per second: {TotalRecords / stopwatch.Elapsed.TotalSeconds:F0}");

                Console.WriteLine("\nPress SPACE to exit...");
                while (Console.ReadKey(true).Key != ConsoleKey.Spacebar) { }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nError during test execution: {ex.Message}");
                throw;
            }
        }

        private static IEnumerable<List<Record>> GenerateBatches(int totalRecords, int batchSize)
        {            
            for (int i = 0; i < totalRecords; i += batchSize)
            {
                var batch = Enumerable.Range(i, Math.Min(batchSize, totalRecords - i))
                    .Select(j => new Record
                    {
                        Data = $"Test record {j}: {Guid.NewGuid()}"
                    })
                    .ToList();

                yield return batch;

                if (i % (totalRecords / 10) == 0)
                    Console.WriteLine($"Batch generated: {i + batch.Count} / {totalRecords}");
            }
        }
    }
}
