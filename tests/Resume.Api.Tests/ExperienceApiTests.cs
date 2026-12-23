using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Resume.Data;
using Resume.DTOs;

namespace Resume.Api.Tests;

public sealed class ExperienceApiTests : IDisposable
{
    private readonly ExperienceApiFactory factory = new();

    [Fact]
    public async Task Development_startup_migrates_a_fresh_database()
    {
        using var development = new ExperienceApiFactory(useDevelopmentStartup: true);
        using var client = development.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = "startup@example.com", password = "Test-password-123!" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Owner_can_create_read_replace_and_delete_experience()
    {
        using var client = await LoginAsync();
        var request = new ExperienceRequest
        {
            Title = " Instructor ", Organization = " UVU ", Description = "Teach CS",
            Start = new DateOnly(2020, 1, 1), End = new DateOnly(2024, 1, 1)
        };
        var created = await client.PostAsJsonAsync("/api/experiences", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var entry = (await created.Content.ReadFromJsonAsync<ExperienceResponse>())!;
        Assert.True(entry.Id > 0);
        Assert.Equal("Instructor", entry.Title);
        Assert.Equal("UVU", entry.Organization);
        Assert.Equal(request.Description, entry.Description);
        Assert.Equal(request.Start, entry.Start);
        Assert.Equal(request.End, entry.End);
        Assert.DoesNotContain("userId", await created.Content.ReadAsStringAsync());
        Assert.Equal($"/api/experiences/{entry.Id}", created.Headers.Location!.OriginalString);
        Assert.Equal(entry, await client.GetFromJsonAsync<ExperienceResponse>(created.Headers.Location));
        Assert.Single((await client.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);

        var updated = await client.PutAsJsonAsync(created.Headers.Location,
            new ExperienceRequest { Title = "Engineer", Organization = "Acme" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var replacement = (await updated.Content.ReadFromJsonAsync<ExperienceResponse>())!;
        Assert.Equal(entry.Id, replacement.Id);
        Assert.Equal("Engineer", replacement.Title);
        Assert.Equal("Acme", replacement.Organization);
        Assert.Null(replacement.Description);
        Assert.Null(replacement.Start);
        Assert.Null(replacement.End);
        Assert.Equal(replacement, await client.GetFromJsonAsync<ExperienceResponse>(created.Headers.Location));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(created.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(created.Headers.Location)).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);
    }

    [Fact]
    public async Task Other_users_cannot_list_read_update_or_delete_an_owners_entry()
    {
        using var owner = await LoginAsync();
        using var other = await LoginAsync();
        var created = await owner.PostAsJsonAsync("/api/experiences", ValidRequest());
        var location = created.Headers.Location!;
        Assert.Empty((await other.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsJsonAsync(location, ValidRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(location)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/experiences")]
    [InlineData("GET", "/api/experiences/1")]
    [InlineData("POST", "/api/experiences")]
    [InlineData("PUT", "/api/experiences/1")]
    [InlineData("DELETE", "/api/experiences/1")]
    public async Task Anonymous_requests_are_rejected(string method, string path)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PUT") request.Content = JsonContent.Create(ValidRequest());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Theory]
    [InlineData("title")]
    [InlineData("organization")]
    [InlineData("titleLength")]
    [InlineData("organizationLength")]
    [InlineData("descriptionLength")]
    [InlineData("dates")]
    public async Task Invalid_requests_are_rejected_without_changing_data(string invalidField)
    {
        using var client = await LoginAsync();
        var created = await client.PostAsJsonAsync("/api/experiences", ValidRequest());
        var original = await created.Content.ReadFromJsonAsync<ExperienceResponse>();
        var request = ValidRequest();
        switch (invalidField)
        {
            case "title": request.Title = "   "; break;
            case "organization": request.Organization = null!; break;
            case "titleLength": request.Title = new string('x', 201); break;
            case "organizationLength": request.Organization = new string('x', 201); break;
            case "descriptionLength": request.Description = new string('x', 10001); break;
            case "dates": request.Start = new(2024, 1, 1); request.End = new(2023, 1, 1); break;
        }
        var post = await client.PostAsJsonAsync("/api/experiences", request);
        Assert.Equal(HttpStatusCode.BadRequest, post.StatusCode);
        var problem = await post.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").EnumerateObject().Any());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync(created.Headers.Location, request)).StatusCode);
        Assert.Equal(original, await client.GetFromJsonAsync<ExperienceResponse>(created.Headers.Location));
        Assert.Single((await client.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);
    }

    [Fact]
    public async Task Missing_entries_return_not_found()
    {
        using var client = await LoginAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/experiences/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/experiences/999", ValidRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/experiences/999")).StatusCode);
    }

    [Fact]
    public async Task Client_cannot_assign_identity_or_ownership()
    {
        using var owner = await LoginAsync();
        using var other = await LoginAsync();
        var payload = new { id = 999, userId = "someone-else", title = "Engineer", organization = "Acme" };
        var created = await owner.PostAsJsonAsync("/api/experiences", payload);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var entry = (await created.Content.ReadFromJsonAsync<ExperienceResponse>())!;
        Assert.NotEqual(999, entry.Id);
        var updated = await owner.PutAsJsonAsync(created.Headers.Location, payload);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(entry.Id, (await updated.Content.ReadFromJsonAsync<ExperienceResponse>())!.Id);
        Assert.Single((await owner.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);
        Assert.Empty((await other.GetFromJsonAsync<ExperienceResponse[]>("/api/experiences"))!);
    }

    private async Task<HttpClient> LoginAsync()
    {
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var credentials = new { email = $"{Guid.NewGuid():N}@example.com", password = "Test-password-123!" };
        (await client.PostAsJsonAsync("/api/auth/register", credentials)).EnsureSuccessStatusCode();
        var login = await client.PostAsJsonAsync("/api/auth/login", credentials);
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.GetProperty("accessToken").GetString());
        return client;
    }

    private static ExperienceRequest ValidRequest() => new() { Title = "Instructor", Organization = "UVU" };
    public void Dispose() => factory.Dispose();
}

internal sealed class ExperienceApiFactory(bool useDevelopmentStartup = false) : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();
        if (!useDevelopmentStartup)
        {
            using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
            db.Database.EnsureCreated();
        }
        builder.UseEnvironment(useDevelopmentStartup ? "Development" : "Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
