using BenchmarkDotNet.Running;
using DbPoolTest;
using DbPoolTest.Data;
using DbPoolTest.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
return;

//var connectionString = "Server=.;Database=BenchDbPooled;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";
//var connectionString = "Server=.;Database=BenchDbNonPooled;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";
var connectionString = "Server=.;Database=BenchDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";

var host = Host.CreateDefaultBuilder(args)
    .ConfigureLogging(logging =>
    {
        logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
    })
    .ConfigureServices((context, services) =>
    {
        services.AddPooledDbContextFactory<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure()
            );
        }, poolSize: 10);

        //services.AddDbContextFactory<ApplicationDbContext>(options =>
        //         {
        //             options.UseSqlServer(
        //                 connectionString,
        //                 sqlOptions => sqlOptions.EnableRetryOnFailure()
        //             );
        //         });

        services.AddSingleton<Writer>();
        services.AddSingleton<PerformanceTest>();
    })
    .Build();

// Creating database schema on startup
using (var scope = host.Services.CreateScope())
{
    var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
    await using var context = await dbContextFactory.CreateDbContextAsync();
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
