using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Resume.Api.Tests;

public sealed class BulletSuggestionTests
{
    private const string Source = "Rebuilt two programming labs.";
    private const string ModelOutput = """
        {
          "suggestions": [
            {"text":"Rebuilt two programming labs.","sourceExcerpt":"Rebuilt two programming labs."},
            {"text":"Won an award.","sourceExcerpt":"Won an award."}
          ],
          "questions": ["Which courses used the labs?"]
        }
        """;

    [Fact]
    public async Task Experience_sends_only_owned_raw_description_and_does_not_change_the_render()
    {
        using var ollama = new FakeOllama(ModelOutput);
        using var app = CreateApp(ollama);
        using var owner = await app.CreateAuthenticatedClientAsync();
        using var other = await app.CreateAuthenticatedClientAsync();
        using var anonymous = app.CreateHttpsClient();
        var id = await AddAsync(owner, "/api/experiences", new
        {
            title = "Private title", organization = "Private organization", description = Source, start = "2001-01-01"
        });
        var emptyId = await AddAsync(owner, "/api/experiences", new { title = "Role", organization = "Lab" });
        var render = $"/api/experiences/{id}/render";
        var suggest = $"{render}/suggest-bullets";
        using var approved = await owner.PutAsJsonAsync(render, new
        {
            title = "Approved heading", organization = "Lab", bullets = new[] { "Already approved." }, approve = true
        });
        approved.EnsureSuccessStatusCode();
        using var savedDraft = await owner.PutAsJsonAsync(render, new
        {
            title = "Unapproved heading", organization = "Lab", bullets = new[] { "Private draft." }
        });
        savedDraft.EnsureSuccessStatusCode();
        var before = await owner.GetStringAsync(render);

        using var anonymousResult = await anonymous.PostAsync(suggest, null);
        using var foreignResult = await other.PostAsync(suggest, null);
        using var emptyResult = await owner.PostAsync($"/api/experiences/{emptyId}/render/suggest-bullets", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResult.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignResult.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, emptyResult.StatusCode);
        Assert.Empty(ollama.Inputs);

        using var response = await owner.PostAsync(suggest, null);
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        await AssertGroundedResultAsync(response);
        Assert.Equal(Source, Assert.Single(ollama.Inputs));
        Assert.Equal(before, await owner.GetStringAsync(render));
    }

    [Fact]
    public async Task Experience_title_suggestions_are_grounded_and_do_not_change_the_render()
    {
        using var ollama = new FakeOllama("""
            {"suggestions":[{"text":"Programming Lab Contributor","sourceExcerpt":"Rebuilt two programming labs."}],"questions":[]}
            """);
        using var app = CreateApp(ollama);
        using var owner = await app.CreateAuthenticatedClientAsync();
        var id = await AddAsync(owner, "/api/experiences", new
        {
            title = "Private title", organization = "Private organization", description = Source
        });
        var render = $"/api/experiences/{id}/render";
        using var savedDraft = await owner.PutAsJsonAsync(render, new
        {
            title = "Unsaved title", organization = "Lab", bullets = new[] { "Private draft." }
        });
        savedDraft.EnsureSuccessStatusCode();
        var before = await owner.GetStringAsync(render);

        using var response = await owner.PostAsync($"{render}/suggest-title", null);

        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var candidate = Assert.Single(result.GetProperty("suggestions").EnumerateArray());
        Assert.Equal("Programming Lab Contributor", candidate.GetProperty("text").GetString());
        Assert.Equal(Source, candidate.GetProperty("sourceExcerpt").GetString());
        Assert.Equal(Source, Assert.Single(ollama.Inputs));
        Assert.Equal(before, await owner.GetStringAsync(render));
    }

    [Fact]
    public async Task Quick_note_uses_the_same_grounding_and_maps_malformed_output_to_bad_gateway()
    {
        using var ollama = new FakeOllama(ModelOutput);
        using var app = CreateApp(ollama);
        using var owner = await app.CreateAuthenticatedClientAsync();
        var id = await AddAsync(owner, "/api/work-notes", new { title = "Private title", text = Source });
        var path = $"/api/work-notes/{id}/bullets/suggest";
        using var response = await owner.PostAsync(path, null);
        response.EnsureSuccessStatusCode();
        await AssertGroundedResultAsync(response);
        Assert.Equal(Source, Assert.Single(ollama.Inputs));

        ollama.Output = "not JSON";
        using var malformed = await owner.PostAsync(path, null);
        Assert.Equal(HttpStatusCode.BadGateway, malformed.StatusCode);
    }

    [Fact]
    public async Task Non_loopback_configuration_is_rejected_before_sending_source()
    {
        using var ollama = new FakeOllama(ModelOutput);
        using var app = CreateApp(ollama, address: "https://example.test");
        using var owner = await app.CreateAuthenticatedClientAsync();
        var id = await AddAsync(owner, "/api/work-notes", new { text = Source });
        using var response = await owner.PostAsync($"/api/work-notes/{id}/bullets/suggest", null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(ollama.Inputs);
    }

    private static ResumeApiFactory CreateApp(FakeOllama ollama, string address = "http://127.0.0.1:11434") =>
        new(settings: new Dictionary<string, string?>
        {
            ["Ollama:BaseUrl"] = address,
            ["Ollama:Model"] = "test-model",
            ["Ollama:Think"] = "false"
        }, configureServices: services => services.PostConfigure<HttpClientFactoryOptions>("Ollama", options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = ollama)));

    private static async Task<int> AddAsync(HttpClient client, string path, object item)
    {
        using var response = await client.PostAsJsonAsync(path, item);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task AssertGroundedResultAsync(HttpResponseMessage response)
    {
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var candidate = Assert.Single(result.GetProperty("suggestions").EnumerateArray());
        Assert.Equal(Source, candidate.GetProperty("text").GetString());
        Assert.Equal(Source, candidate.GetProperty("sourceExcerpt").GetString());
        Assert.Equal("Which courses used the labs?", Assert.Single(result.GetProperty("questions").EnumerateArray()).GetString());
    }

    private sealed class FakeOllama(string output) : HttpMessageHandler
    {
        public string Output { get; set; } = output;
        public List<string?> Inputs { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("http://127.0.0.1:11434/api/chat", request.RequestUri?.AbsoluteUri);
            var payload = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
            Assert.Equal("test-model", payload.GetProperty("model").GetString());
            Assert.False(payload.GetProperty("think").GetBoolean());
            Assert.Equal(JsonValueKind.Object, payload.GetProperty("format").ValueKind);
            using var input = JsonDocument.Parse(payload.GetProperty("messages")[1].GetProperty("content").GetString()!);
            Inputs.Add(Assert.Single(input.RootElement.EnumerateObject()).Value.GetString());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { message = new { content = Output } })
            };
        }
    }
}
