using System.Diagnostics;
using System.Security.Cryptography;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Lexora.Tests;

// Each run owns a fresh PostgreSQL schema, even when jobs share a server.
public class WorkspaceFixture : IAsyncLifetime
{
    public static readonly System.Text.Json.JsonSerializerOptions ApiJson = new(System.Text.Json.JsonSerializerDefaults.Web)
        { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    private readonly string schema = "lexora_test_" + Guid.NewGuid().ToString("N");
    private readonly string connection = Environment.GetEnvironmentVariable("LEXORA_TEST_CONNECTION")
        ?? throw new InvalidOperationException("Set LEXORA_TEST_CONNECTION to a disposable PostgreSQL database, as described in README.md.");
    public string Password { get; } = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
    public WebApplicationFactory<Program> App { get; private set; } = null!;
    public string ScopedConnection => new NpgsqlConnectionStringBuilder(connection) { SearchPath = schema }.ConnectionString;
    public static readonly DateTimeOffset SeedDate = new(2030, 6, 17, 10, 0, 0, TimeSpan.Zero);

    public async Task InitializeAsync()
    {
        await ExecuteAsync($"CREATE SCHEMA {schema}");
        App = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Development");
            host.UseSetting("ConnectionStrings:Workspace", ScopedConnection);
            host.UseSetting("LocalHttp", "true");
            host.ConfigureServices(services => services.AddSingleton<TimeProvider>(new FixedTime()));
        });
        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        await db.Database.MigrateAsync();
        await SeedAsync(scope.ServiceProvider);
        await SeedAsync(scope.ServiceProvider);
    }

    private Task SeedAsync(IServiceProvider services) => DemoInitializer.SeedAsync(
        services.GetRequiredService<WorkspaceDb>(), services.GetRequiredService<UserManager<AdminUser>>(),
        services.GetRequiredService<RoleManager<IdentityRole<Guid>>>(), Password, SeedDate);

    private async Task ExecuteAsync(string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (App is not null) await App.DisposeAsync();
        await ExecuteAsync($"DROP SCHEMA IF EXISTS {schema} CASCADE");
    }

    private class FixedTime : TimeProvider
    {
        private readonly Stopwatch elapsed = Stopwatch.StartNew();
        public override DateTimeOffset GetUtcNow() => SeedDate + elapsed.Elapsed;
    }
}
