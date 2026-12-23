using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Resume.Data;

namespace Resume.Api.Tests;

internal sealed class ResumeApiFactory(
    bool useDevelopmentStartup = false,
    string connectionString = "Data Source=:memory:",
    DirectoryInfo? keys = null,
    IReadOnlyDictionary<string, string?>? settings = null,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new(connectionString);

    public HttpClient CreateHttpsClient() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });

    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateHttpsClient();
        try
        {
            var credentials = new { email = $"{Guid.NewGuid():N}@example.com", password = "Test-password-123!" };
            using var register = await client.PostAsJsonAsync("/api/auth/register", credentials);
            register.EnsureSuccessStatusCode();
            using var login = await client.PostAsJsonAsync("/api/auth/login?useCookies=false", credentials);
            login.EnsureSuccessStatusCode();
            var token = await login.Content.ReadFromJsonAsync<JsonElement>();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token.GetProperty("accessToken").GetString());
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();
        if (!useDevelopmentStartup)
        {
            using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
            db.Database.EnsureCreated();
        }
        builder.UseEnvironment(useDevelopmentStartup ? "Development" : "Testing");
        if (settings is not null)
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        builder.ConfigureServices(services =>
        {
            if (keys is not null)
                services.AddDataProtection().PersistKeysToFileSystem(keys);
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
            configureServices?.Invoke(services);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
