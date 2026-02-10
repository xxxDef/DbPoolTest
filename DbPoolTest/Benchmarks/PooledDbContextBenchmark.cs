using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using DbPoolTest.Data;
using DbPoolTest.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DbPoolTest.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net90)]
public class PooledDbContextBenchmark
{
    private ServiceProvider _serviceProvider = null!;
    private IDbContextFactory<ApplicationDbContext> _dbContextFactory = null!;

    private IReadOnlyList<int> _batchIndexes = null!;

    private const int BatchSize = 100;
    private const int TotalRecords = 3_000_000;
    private const int MaxDegreeOfParallelism = 10;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _batchIndexes = CreateBatchIndexes();

        var services = new ServiceCollection();

        services.AddPooledDbContextFactory<ApplicationDbContext>(
            options =>
            {
                options.UseSqlServer("Server=localhost;Database=BenchDbPooled;Trusted_Connection=True;TrustServerCertificate=True");
            },
            poolSize: MaxDegreeOfParallelism);

        _serviceProvider = services.BuildServiceProvider();
        _dbContextFactory = _serviceProvider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
    }

    [IterationSetup]
    public void ResetDatabase()
    {
        using var context = _dbContextFactory.CreateDbContext();
        context.Database.ExecuteSqlRaw("TRUNCATE TABLE Records");
    }

    [Benchmark]
    public async Task InsertPooled()
    {
        await Parallel.ForEachAsync(
            _batchIndexes,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxDegreeOfParallelism
            },
            InsertBatchAsync);
    }

    private async ValueTask InsertBatchAsync(
        int batchIndex,
        CancellationToken cancellationToken)
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        context.ChangeTracker.AutoDetectChangesEnabled = false;

        var batch = CreateBatch(batchIndex);

        context.Records.AddRange(batch);
        await context.SaveChangesAsync(cancellationToken);

        context.ChangeTracker.Clear();
    }

    private static List<Record> CreateBatch(int batchIndex)
    {
        var start = batchIndex * BatchSize;
        var batch = new List<Record>(BatchSize);

        for (int i = 0; i < BatchSize; i++)
        {
            batch.Add(new Record
            {
                Data = $"Record {start + i}"
            });
        }

        return batch;
    }

    private static IReadOnlyList<int> CreateBatchIndexes()
    {
        var totalBatches = TotalRecords / BatchSize;
        return Enumerable.Range(0, totalBatches).ToArray();
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        _serviceProvider.Dispose();
    }
}