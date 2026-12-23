using System.Net;
using System.Net.Http.Json;

namespace Resume.Api.Tests;

public sealed class WorkNoteTests
{
    [Fact]
    public async Task Raw_notes_persist_and_can_only_be_managed_by_their_owner()
    {
        using var app = new ResumeApiFactory(useDevelopmentStartup: true);
        using var owner = await app.CreateAuthenticatedClientAsync();
        using var other = await app.CreateAuthenticatedClientAsync();
        using var anonymous = app.CreateHttpsClient();
        const string path = "/api/work-notes";

        using var unauthorized = await anonymous.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        using var blank = await owner.PostAsJsonAsync(path, new { text = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);

        using var created = await owner.PostAsJsonAsync(path, new { text = "  Shipped a new lab.\nHelped three instructors.  " });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var entry = Assert.IsType<Note>(await created.Content.ReadFromJsonAsync<Note>());
        Assert.Equal("Shipped a new lab.\nHelped three instructors.", entry.Text);
        var location = created.Headers.Location;
        Assert.NotNull(location);
        Assert.Equal(entry, await owner.GetFromJsonAsync<Note>(location));
        Assert.Equal(entry, Assert.Single((await owner.GetFromJsonAsync<Note[]>(path))!));
        Assert.Empty((await other.GetFromJsonAsync<Note[]>(path))!);

        using var foreignGet = await other.GetAsync(location);
        using var foreignUpdate = await other.PutAsJsonAsync(location, new { text = "Other user's edit" });
        using var foreignDelete = await other.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, foreignGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignDelete.StatusCode);
        Assert.Equal(entry, await owner.GetFromJsonAsync<Note>(location));

        using var updated = await owner.PutAsJsonAsync(location, new { text = "Revised note." });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(entry with { Text = "Revised note." }, await owner.GetFromJsonAsync<Note>(location));
        using var deleted = await owner.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<Note[]>(path))!);
    }

    private sealed record Note(int Id, string Text);
}
