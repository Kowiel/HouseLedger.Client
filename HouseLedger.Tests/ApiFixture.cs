using HouseLedger.Server.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HouseLedger.Tests;

// Starts the real server in Development, so it talks to the databases from .env.development.
public class ApiFixture : WebApplicationFactory<HouseLedger.Server.Program>, IAsyncLifetime
{
    public ApiFixture()
    {
        // Program looks for the env file relative to the current directory.
        var serverDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "HouseLedger.Server"));
        Directory.SetCurrentDirectory(serverDirectory);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseEnvironment("Development");

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<HouseLedgerDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<SessionDbContext>().Database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
