using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Resume.Services;

internal sealed class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://127.0.0.1:11434";
    public string? Model { get; set; }
    public bool? Think { get; set; }
}

internal enum OllamaFailure
{
    NotConfigured,
    Unavailable,
    ModelNotFound,
    Timeout,
    RejectedRequest,
    InvalidResponse
}

internal sealed class OllamaException(OllamaFailure failure) : Exception(failure.ToString())
{
    public OllamaFailure Failure { get; } = failure;
}

internal sealed class OllamaChatClient(HttpClient http, IOptions<OllamaOptions> configuration)
{
    public async Task<T> CompleteAsync<T>(
        string instructions, JsonElement schema, object source, CancellationToken ct) where T : class
    {
        var options = configuration.Value;
        // Private source material must stay local even if configuration changes.
        if (string.IsNullOrWhiteSpace(options.Model) ||
            !Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            !baseUri.IsLoopback || baseUri.Scheme is not ("http" or "https") ||
            baseUri.UserInfo.Length != 0)
            throw new OllamaException(OllamaFailure.NotConfigured);

        var payload = new Dictionary<string, object>
        {
            ["model"] = options.Model.Trim(),
            ["stream"] = false,
            ["format"] = schema,
            ["options"] = new { temperature = 0.2, num_predict = 1600 },
            ["messages"] = new[]
            {
                new { role = "system", content = instructions },
                new { role = "user", content = JsonSerializer.Serialize(source, JsonSerializerOptions.Web) }
            }
        };
        if (options.Think is bool think)
            payload["think"] = think;

        try
        {
            using var response = await http.PostAsJsonAsync(new Uri(baseUri, "/api/chat"), payload, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new OllamaException(OllamaFailure.ModelNotFound);
            if (!response.IsSuccessStatusCode)
                throw new OllamaException(OllamaFailure.RejectedRequest);

            var chat = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
            if (string.IsNullOrWhiteSpace(chat?.Message?.Content))
                throw new OllamaException(OllamaFailure.InvalidResponse);

            return JsonSerializer.Deserialize<T>(chat.Message.Content, JsonSerializerOptions.Web)
                ?? throw new OllamaException(OllamaFailure.InvalidResponse);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new OllamaException(OllamaFailure.Timeout);
        }
        catch (HttpRequestException)
        {
            throw new OllamaException(OllamaFailure.Unavailable);
        }
        catch (JsonException)
        {
            throw new OllamaException(OllamaFailure.InvalidResponse);
        }
    }

    private sealed record ChatResponse(ChatMessage? Message);
    private sealed record ChatMessage(string? Content);
}
