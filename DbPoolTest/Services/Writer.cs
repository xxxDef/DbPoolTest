using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using DbPoolTest.Data;
using DbPoolTest.Models;
using Microsoft.Extensions.DependencyInjection;

namespace DbPoolTest.Services
{
    public class Writer
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentBag<int> _uniqueContextHashes = new ConcurrentBag<int>();

        public Writer(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task Write(IEnumerable<List<Record>> batches, CancellationToken ct)
        {
           // _uniqueContextHashes.Clear();

            var semaphore = new SemaphoreSlim(10);
            var tasks = batches.Select(async batch =>
            {
                await semaphore.WaitAsync(ct);
                try
                {
                    await ProcessBatchAsync(batch, ct);
                }
                finally
                {
                    semaphore.Release();
                }
            }).ToList();

            await Task.WhenAll(tasks);

            //int uniqueContextCount = _uniqueContextHashes.Distinct().Count();
            //Console.WriteLine($"Unique DbContexts used from pool: {uniqueContextCount}");
        }

        private async Task ProcessBatchAsync(List<Record> batch, CancellationToken ct)
        {
            using var scope = _serviceProvider.CreateScope();
            using var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            //int contextHash = RuntimeHelpers.GetHashCode(context);
            //_uniqueContextHashes.Add(contextHash);

            context.ChangeTracker.AutoDetectChangesEnabled = false;

            await context.Records.AddRangeAsync(batch, ct);
            await context.SaveChangesAsync(ct);
        }
    }
}
