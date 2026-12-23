using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Resume.Api.Tests;

public sealed class ExperienceRenderTests
{
    [Fact]
    public async Task Export_changes_only_when_the_render_is_approved_again()
    {
        using var app = new ResumeApiFactory(useDevelopmentStartup: true);
        using var owner = await app.CreateAuthenticatedClientAsync();
        using var other = await app.CreateAuthenticatedClientAsync();
        var source = await AddAsync(owner, "/api/experiences", new
        {
            title = "Messy role", organization = "Lab", description = "Ask Sam for numbers",
            start = "2018-08-01"
        });
        var contact = await AddAsync(owner, "/api/contacts", new { fullName = "Ada Example" });
        var sourcePath = $"/api/experiences/{source}";
        var renderPath = $"{sourcePath}/render";
        var exportPath = $"/api/resumes/render?contactId={contact}";

        Assert.Equal(new Review(null, null), await owner.GetFromJsonAsync<Review>(renderPath));
        Assert.False((await owner.GetFromJsonAsync<Source>(sourcePath))!.HasApprovedRender);

        var draft = new Render("  Lab Instructor  ", "College", "2019-09-01", "2020-05-01", [" Rebuilt a lab. "]);
        using var foreignGet = await other.GetAsync(renderPath);
        using var foreignPut = await other.PutAsJsonAsync(renderPath, Payload(draft, approve: true));
        Assert.Equal(HttpStatusCode.NotFound, foreignGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignPut.StatusCode);

        var saved = await SaveAsync(owner, renderPath, draft, approve: false);
        Assert.Null(saved.Approved);
        Assert.Equal("Lab Instructor", saved.Draft!.Title);
        Assert.Equal(["Rebuilt a lab."], saved.Draft.Bullets);
        Assert.DoesNotContain("<h2>Experience</h2>", await owner.GetStringAsync(exportPath));

        var approved = await SaveAsync(owner, renderPath, draft, approve: true);
        Assert.Equal("Lab Instructor", approved.Approved!.Title);
        Assert.True(Assert.Single((await owner.GetFromJsonAsync<Source[]>("/api/experiences"))!).HasApprovedRender);
        var initialHtml = await owner.GetStringAsync(exportPath);
        Assert.Contains("Lab Instructor", initialHtml);
        Assert.Contains("College · Sep 2019 – May 2020", WebUtility.HtmlDecode(initialHtml));
        Assert.Contains("<li>Rebuilt a lab.</li>", initialHtml);
        Assert.DoesNotContain("Messy role", initialHtml);
        Assert.DoesNotContain("Ask Sam for numbers", initialHtml);

        using var sourceEdit = await owner.PutAsJsonAsync(sourcePath, new
        {
            title = "Renamed source", organization = "Different lab", description = "New scratch text",
            start = "2022-01-01"
        });
        sourceEdit.EnsureSuccessStatusCode();
        Assert.True((await sourceEdit.Content.ReadFromJsonAsync<Source>())!.HasApprovedRender);
        var revision = draft with { Title = "Course Instructor", Organization = "Campus", Start = "2020-01-01", Bullets = ["New bullet."] };
        await SaveAsync(owner, renderPath, revision, approve: false);
        Assert.Equal(initialHtml, await owner.GetStringAsync(exportPath));
        var reopened = (await owner.GetFromJsonAsync<Review>(renderPath))!;
        Assert.Equal("Course Instructor", reopened.Draft!.Title);
        Assert.Equal("Lab Instructor", reopened.Approved!.Title);

        await SaveAsync(owner, renderPath, revision, approve: true);
        var updatedHtml = await owner.GetStringAsync(exportPath);
        Assert.Contains("Course Instructor", updatedHtml);
        Assert.Contains("Campus · Jan 2020", WebUtility.HtmlDecode(updatedHtml));
        Assert.Contains("New bullet.", updatedHtml);
        Assert.DoesNotContain("Lab Instructor", updatedHtml);
        Assert.DoesNotContain("New scratch text", updatedHtml);
        Assert.Equal("New scratch text", (await owner.GetFromJsonAsync<Source>(sourcePath))!.Description);
    }

    [Fact]
    public async Task Partial_render_can_be_saved_but_approval_requires_a_valid_heading()
    {
        using var app = new ResumeApiFactory();
        using var owner = await app.CreateAuthenticatedClientAsync();
        var source = await AddAsync(owner, "/api/experiences", new { title = "Role", organization = "Lab" });
        var path = $"/api/experiences/{source}/render";
        var incomplete = new Render(" ", "", null, null, []);
        var review = await SaveAsync(owner, path, incomplete, approve: false);
        Assert.Equal("", review.Draft!.Title);

        var complete = incomplete with { Title = "Instructor", Organization = "College" };
        foreach (var invalid in new[]
        {
            incomplete,
            complete with { Start = "2024-01-01", End = "2023-01-01" },
            complete with { Bullets = [new string('a', 501)] },
            complete with { Bullets = Enumerable.Repeat("Bullet", 21).ToArray() }
        })
        {
            using var response = await owner.PutAsJsonAsync(path, Payload(invalid, approve: true));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Null((await owner.GetFromJsonAsync<Review>(path))!.Approved);
        Assert.Empty((await SaveAsync(owner, path, complete, approve: true)).Approved!.Bullets);
    }

    private static object Payload(Render fields, bool approve) =>
        new { fields.Title, fields.Organization, fields.Start, fields.End, fields.Bullets, approve };

    private static async Task<Review> SaveAsync(HttpClient client, string path, Render fields, bool approve)
    {
        using var response = await client.PutAsJsonAsync(path, Payload(fields, approve));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Review>())!;
    }

    private static async Task<int> AddAsync(HttpClient client, string path, object item)
    {
        using var response = await client.PostAsJsonAsync(path, item);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private sealed record Review(Render? Draft, Render? Approved);
    private sealed record Render(string Title, string Organization, string? Start, string? End, string[] Bullets);
    private sealed record Source(string? Description, bool HasApprovedRender);
}
