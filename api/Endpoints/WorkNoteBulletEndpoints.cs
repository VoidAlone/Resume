using System.Security.Claims;
using Resume.Models.ResumeModels;
using Resume.Services;

namespace Resume.Endpoints;

internal static class WorkNoteBulletEndpoints
{
    private const int MaxBullets = 6;
    private const int MaxBulletLength = 500;

    // Inherits authorization and no-store from the parent work-notes group.
    public static void MapWorkNoteBulletEndpoints(this RouteGroupBuilder workNotes)
    {
        var group = workNotes.MapGroup("/{id:int}/bullets");
        group.MapGet("/", GetAsync);
        group.MapPut("/", SaveAsync);
        group.MapPost("/suggest", SuggestAsync);
        group.MapDelete("/approval", RemoveApprovalAsync);
    }

    private static async Task<IResult> GetAsync(
        int id, ClaimsPrincipal user, WorkNoteBulletService service, CancellationToken ct) =>
        ToResult(await service.GetAsync(id, WorkNoteEndpoints.UserId(user), ct));

    private static async Task<IResult> SaveAsync(
        int id, WorkNoteBulletsRequest request, ClaimsPrincipal user, WorkNoteBulletService service, CancellationToken ct)
    {
        if (request.Bullets is null or { Length: > MaxBullets })
            return Invalid($"Provide at most {MaxBullets} bullets.");

        var bullets = request.Bullets.Select(bullet => bullet?.Trim() ?? string.Empty).ToArray();
        if (request.Approve && bullets.Length == 0)
            return Invalid("Add at least one bullet before approving.");
        if (bullets.Any(bullet => bullet.Length is 0 or > MaxBulletLength || bullet.Contains('\n') || bullet.Contains('\r')))
            return Invalid($"Each bullet must be a single line of 1–{MaxBulletLength} characters.");

        return ToResult(await service.SaveAsync(id, WorkNoteEndpoints.UserId(user), bullets, request.Approve, ct));
    }

    private static async Task<IResult> RemoveApprovalAsync(
        int id, ClaimsPrincipal user, WorkNoteBulletService service, CancellationToken ct) =>
        ToResult(await service.RemoveApprovalAsync(id, WorkNoteEndpoints.UserId(user), ct));

    private static async Task<IResult> SuggestAsync(
        int id, ClaimsPrincipal user, ICrudService<WorkNote> notes, OllamaBulletSuggester suggester, CancellationToken ct)
    {
        var note = await notes.GetByIdAsync(id, WorkNoteEndpoints.UserId(user), ct);
        if (note is null)
            return Results.NotFound();

        try
        {
            return Results.Ok(await suggester.SuggestAsync(note.Text, ct));
        }
        catch (OllamaSuggestionException error)
        {
            var (status, detail) = error.Failure switch
            {
                OllamaFailure.NotConfigured => (503, "Set Ollama__Model and use a loopback Ollama address, then restart the API."),
                OllamaFailure.Unavailable => (503, "Could not connect to Ollama. Start Ollama and try again."),
                OllamaFailure.ModelNotFound => (503, "Ollama couldn't find the configured model. Check the exact tag with ollama list."),
                OllamaFailure.Timeout => (504, "Ollama took too long to respond. Try again once the model has loaded."),
                OllamaFailure.RejectedRequest => (502, "Ollama couldn't run this request. Check the model, its thinking setting, and the Ollama logs."),
                _ => (502, "Ollama didn't return usable suggestions or questions. Try again or add more detail to the note.")
            };
            return Results.Problem(title: "Couldn't suggest bullets", detail: detail, statusCode: status);
        }
    }

    private static IResult ToResult(WorkNoteBullets? bullets) =>
        bullets is null ? Results.NotFound() : Results.Ok(bullets);

    private static IResult Invalid(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["bullets"] = [message] });
}

internal sealed record WorkNoteBulletsRequest(string?[]? Bullets, bool Approve = false);
