using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Resume.Api.Tests;

public sealed class ResumeExportTests : IDisposable
{
    private readonly ResumeApiFactory factory = new();

    [Fact]
    public async Task Export_uses_saved_content_in_a_printable_encoded_document()
    {
        using var development = new ResumeApiFactory(useDevelopmentStartup: true);
        using var client = await development.CreateAuthenticatedClientAsync();
        var contact = await AddAsync(client, "contacts", new
        {
            fullName = "Ada & Co.", email = "ada@example.com", phone = "555-0100"
        });
        var profile = await AddAsync(client, "profiles", new
        {
            name = "Work", summary = "Builds tools for <people>.", targetCriteria = "Private targeting notes"
        });
        var older = await AddAsync(client, "experiences", new { title = "Old source", organization = "Lab" });
        var newer = await AddAsync(client, "experiences", new
        {
            title = "New source", organization = "University", description = "Private experience description"
        });
        await ApproveAsync(client, older, new
        {
            title = "Older position", organization = "Lab", start = "2018-04-01", approve = true
        });
        await ApproveAsync(client, newer, new
        {
            title = "Newer position", organization = "University", start = "2021-08-01",
            bullets = new[] { "Designed <curriculum>.", "Taught CS." }, approve = true
        });
        var education = await AddAsync(client, "education", new
        {
            institution = "Local College", credential = "B.S.", fieldOfStudy = "Computer Science", gpa = 3.8
        });
        await AddAsync(client, "courses", new { educationId = education, name = "Data Structures" });
        await AddAsync(client, "projects", new { name = "Course Planner" });
        await AddAsync(client, "skills", new { name = "C#" });
        await AddAsync(client, "certificates", new { name = "Teaching Certificate", date = "2020-05-01" });

        using var response = await client.GetAsync($"/api/resumes/render?contactId={contact}&profileId={profile}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("@media print", html);
        Assert.Contains("Ada &amp; Co.", html);
        Assert.Contains("ada@example.com", html);
        Assert.Contains("Builds tools for &lt;people&gt;.", html);
        Assert.DoesNotContain("Private targeting notes", html);
        Assert.DoesNotContain("Private experience description", html);
        Assert.Contains("Designed &lt;curriculum&gt;.", html);
        Assert.DoesNotContain("<curriculum>", html);
        Assert.Contains("Newer position", html);
        Assert.Contains("Older position", html);
        foreach (var expected in new[]
        {
            "Local College", "B.S. in Computer Science", "GPA: 3.8", "Data Structures",
            "Course Planner", "C#", "Teaching Certificate"
        })
            Assert.Contains(expected, html);
        Assert.True(html.IndexOf("Newer position", StringComparison.Ordinal) <
                    html.IndexOf("Older position", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Export_only_reads_owned_content_and_unknown_or_foreign_ids_return_not_found()
    {
        using var owner = await factory.CreateAuthenticatedClientAsync();
        using var other = await factory.CreateAuthenticatedClientAsync();
        var contact = await AddAsync(owner, "contacts", new { fullName = "Owner Name" });
        var foreignContact = await AddAsync(other, "contacts", new { fullName = "Foreign Name" });
        var foreignProfile = await AddAsync(other, "profiles", new { name = "Summary", summary = "Foreign Summary" });
        var foreignExperience = await AddAsync(other, "experiences", new { title = "Foreign Source", organization = "Lab" });
        await ApproveAsync(other, foreignExperience, new { title = "Foreign Experience", organization = "Lab", approve = true });
        await AddAsync(other, "education", new { institution = "Foreign School" });
        await AddAsync(other, "projects", new { name = "Foreign Project" });
        await AddAsync(other, "skills", new { name = "Foreign Skill" });
        await AddAsync(other, "certificates", new { name = "Foreign Certificate", date = "2020-05-01" });

        var html = await owner.GetStringAsync($"/api/resumes/render?contactId={contact}");
        Assert.Contains("Owner Name", html);
        Assert.DoesNotContain("Foreign", html);
        Assert.DoesNotContain("<h2", html); // no empty sections in a contact-only resume

        foreach (var query in new[] { $"contactId={foreignContact}", $"contactId={contact}&profileId={foreignProfile}", "contactId=9999" })
        {
            using var response = await owner.GetAsync($"/api/resumes/render?{query}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Fact]
    public async Task Export_requires_authentication_and_a_valid_contact()
    {
        using var anonymous = factory.CreateHttpsClient();
        using var unauthorized = await anonymous.GetAsync("/api/resumes/render?contactId=1");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using var client = await factory.CreateAuthenticatedClientAsync();
        var blankContact = await AddAsync(client, "contacts", new { fullName = "   " });
        foreach (var query in new[] { "", "?contactId=0", $"?contactId={blankContact}", $"?contactId={blankContact}&profileId=0" })
        {
            using var response = await client.GetAsync($"/api/resumes/render{query}");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    private static async Task<int> AddAsync(HttpClient client, string section, object entry)
    {
        using var created = await client.PostAsJsonAsync($"/api/{section}", entry);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task ApproveAsync(HttpClient client, int source, object render)
    {
        using var response = await client.PutAsJsonAsync($"/api/experiences/{source}/render", render);
        response.EnsureSuccessStatusCode();
    }

    public void Dispose() => factory.Dispose();
}
