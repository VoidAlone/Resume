using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Resume.Api.Tests;

public sealed class WorkNoteBulletTests
{
    [Fact]
    public async Task Export_uses_only_the_selected_notes_last_approved_bullets()
    {
        using var app = new ResumeApiFactory(useDevelopmentStartup: true);
        using var owner = await app.CreateAuthenticatedClientAsync();
        using var other = await app.CreateAuthenticatedClientAsync();
        var contact = await AddAsync(owner, "contacts", new { fullName = "Ada Example" });
        var note = await AddAsync(owner, "work-notes", new { title = "Private note title", text = "Private source note" });
        var otherContact = await AddAsync(other, "contacts", new { fullName = "Other Person" });
        var reviewPath = $"/api/work-notes/{note}/bullets";
        var exportPath = $"/api/resumes/render?contactId={contact}&workNoteId={note}";

        var initial = await owner.GetFromJsonAsync<Bullets>(reviewPath);
        Assert.NotNull(initial);
        Assert.Empty(initial.Draft);
        Assert.Empty(initial.Approved);

        await SaveAsync(owner, reviewPath, "Early draft", approve: false);
        using var pending = await owner.GetAsync(exportPath);
        Assert.Equal(HttpStatusCode.BadRequest, pending.StatusCode);

        var approved = await SaveAsync(owner, reviewPath, "Developed <lab materials>.", approve: true);
        Assert.Equal(["Developed <lab materials>."], approved.Approved);
        var edited = await SaveAsync(owner, reviewPath, "Revision not yet approved", approve: false);
        Assert.Equal(["Revision not yet approved"], edited.Draft);
        Assert.Equal(approved.Approved, edited.Approved);
        using var source = await owner.GetAsync($"/api/work-notes/{note}");
        Assert.Equal("Private source note", (await source.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("text").GetString());

        var html = await owner.GetStringAsync(exportPath);
        Assert.Contains("Developed &lt;lab materials&gt;.", html);
        Assert.DoesNotContain("Revision not yet approved", html);
        Assert.DoesNotContain("Private note title", html);
        Assert.DoesNotContain("Private source note", html);
        Assert.DoesNotContain("Selected Accomplishments", await owner.GetStringAsync($"/api/resumes/render?contactId={contact}"));

        using var foreignRead = await other.GetAsync(reviewPath);
        using var foreignWrite = await other.PutAsJsonAsync(reviewPath, new { bullets = new[] { "Other user's text" }, approve = true });
        using var foreignRevoke = await other.DeleteAsync($"{reviewPath}/approval");
        using var foreignExport = await other.GetAsync($"/api/resumes/render?contactId={otherContact}&workNoteId={note}");
        Assert.Equal(HttpStatusCode.NotFound, foreignRead.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignWrite.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignRevoke.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignExport.StatusCode);

        using var revoked = await owner.DeleteAsync($"{reviewPath}/approval");
        Assert.Equal(HttpStatusCode.OK, revoked.StatusCode);
        var remaining = await revoked.Content.ReadFromJsonAsync<Bullets>();
        Assert.NotNull(remaining);
        Assert.Equal(edited.Draft, remaining.Draft);
        Assert.Empty(remaining.Approved);
        using var afterRevoke = await owner.GetAsync(exportPath);
        Assert.Equal(HttpStatusCode.BadRequest, afterRevoke.StatusCode);
    }

    private static async Task<int> AddAsync(HttpClient client, string resource, object item)
    {
        using var created = await client.PostAsJsonAsync($"/api/{resource}", item);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<Bullets> SaveAsync(HttpClient client, string path, string bullet, bool approve)
    {
        using var response = await client.PutAsJsonAsync(path, new { bullets = new[] { bullet }, approve });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Bullets>())!;
    }

    private sealed record Bullets(string[] Draft, string[] Approved);
}
