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
        catch (OllamaException error)
        {
            return OllamaProblems.ForSuggestion(error, "Couldn't suggest bullets");
        }
    }

    private static IResult ToResult(WorkNoteBullets? bullets) =>
        bullets is null ? Results.NotFound() : Results.Ok(bullets);

    private static IResult Invalid(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["bullets"] = [message] });
}

internal sealed record WorkNoteBulletsRequest(string?[]? Bullets, bool Approve = false);
