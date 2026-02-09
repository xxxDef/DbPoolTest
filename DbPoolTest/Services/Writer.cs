using DbPoolTest.Data;
using DbPoolTest.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace DbPoolTest.Services
{
    public class Writer
    {
        private readonly IDbContextFactory<ApplicationDbContext> _dbContextFactory;
        private readonly ConcurrentBag<int> _uniqueContextHashes = new();

        public Writer(IDbContextFactory<ApplicationDbContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task Write(IAsyncEnumerable<IEnumerable<Record>> batches, CancellationToken ct)
        {
            _uniqueContextHashes.Clear();

            await Parallel.ForEachAsync(batches,
                new ParallelOptions { MaxDegreeOfParallelism = 10, CancellationToken = ct },
                async (batch, ct) =>
            {
                await using var context = await _dbContextFactory.CreateDbContextAsync(ct);

                //int contextHash = RuntimeHelpers.GetHashCode(context);
                //_uniqueContextHashes.Add(contextHash);

                context.ChangeTracker.AutoDetectChangesEnabled = false;

                await context.Records.AddRangeAsync(batch, ct);
                await context.SaveChangesAsync(ct);

                context.ChangeTracker.Clear();
            });

            int uniqueContextCount = _uniqueContextHashes.Distinct().Count();
            Console.WriteLine($"Unique DbContexts used from pool: {uniqueContextCount}");
        }
    }
}
