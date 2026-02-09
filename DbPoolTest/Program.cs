using System;
using System.Threading;
using System.Threading.Tasks;
using DbPoolTest;
using DbPoolTest.Data;
using DbPoolTest.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var connectionString = "Server=.;Database=PoolTest;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";

var host = Host.CreateDefaultBuilder(args)
    .ConfigureLogging(logging =>
    {
        logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
    })
    .ConfigureServices((context, services) =>
    {
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure()
            );
        });

        services.AddSingleton<Writer>();
        services.AddSingleton<PerformanceTest>();
    })
    .Build();

// Creating database schema on startup
using (var scope = host.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await context.Database.EnsureCreatedAsync();
    Console.WriteLine("Database schema is ready\n");
}

using var mainScope = host.Services.CreateScope();
var performanceTest = mainScope.ServiceProvider.GetRequiredService<PerformanceTest>();

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    await performanceTest.RunAsync(cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("\nTest was cancelled by user.");
}
finally
{
    cts.Dispose();
}
