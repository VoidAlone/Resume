using System.Security.Claims;
using Resume.Models.ResumeModels;
using Resume.Services;

namespace Resume.Endpoints;

internal static class ExperienceRenderEndpoints
{
    internal static void MapExperienceRenderEndpoints(this RouteGroupBuilder experiences)
    {
        var render = experiences.MapGroup("/{id:int}/render");
        render.MapGet("/", GetAsync);
        render.MapPut("/", SaveAsync);
        render.MapPost("/suggest-bullets", SuggestBulletsAsync);
        render.MapPost("/suggest-title", SuggestTitleAsync);
    }

    private static async Task<IResult> GetAsync(
        int id, ClaimsPrincipal user, ExperienceRenderService renders, CancellationToken ct)
    {
        var review = await renders.GetAsync(id, UserId(user), ct);
        return review is null ? Results.NotFound() : Results.Ok(review);
    }

    private static async Task<IResult> SaveAsync(
        int id, ExperienceRenderRequest request, ClaimsPrincipal user, ExperienceRenderService renders, CancellationToken ct)
    {
        var draft = request.Normalize();
        var errors = Validate(draft, request.Approve);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var review = await renders.SaveAsync(id, UserId(user), draft, request.Approve, ct);
        return review is null ? Results.NotFound() : Results.Ok(review);
    }

    private static async Task<IResult> SuggestBulletsAsync(
        int id, ClaimsPrincipal user, ExperienceService experiences, OllamaBulletSuggester suggester, CancellationToken ct)
    {
        var experience = await experiences.GetByIdAsync(id, UserId(user), ct);
        if (experience is null)
            return Results.NotFound();
        if (string.IsNullOrWhiteSpace(experience.Description))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = ["Add a description to the raw experience before asking for bullet suggestions."]
            });

        try
        {
            return Results.Ok(await suggester.SuggestAsync(experience.Description, ct));
        }
        catch (OllamaException error)
        {
            return OllamaProblems.ForSuggestion(error, "Couldn't suggest bullets");
        }
    }

    private static async Task<IResult> SuggestTitleAsync(
        int id, ClaimsPrincipal user, ExperienceService experiences, OllamaTitleSuggester suggester, CancellationToken ct)
    {
        var experience = await experiences.GetByIdAsync(id, UserId(user), ct);
        if (experience is null)
            return Results.NotFound();
        if (string.IsNullOrWhiteSpace(experience.Description))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = ["Add a description to the raw experience before asking for title suggestions."]
            });
        try
        {
            return Results.Ok(await suggester.SuggestAsync(experience.Description, ct));
        }
        catch (OllamaException error)
        {
            return OllamaProblems.ForSuggestion(error, "Couldn't suggest titles");
        }
    }

    private static Dictionary<string, string[]> Validate(ExperienceRenderFields draft, bool approve)
    {
        var errors = new Dictionary<string, string[]>();
        if (draft.Title.Length > 200)
            errors["title"] = ["Use at most 200 characters for the title."];
        else if (approve && draft.Title.Length == 0)
            errors["title"] = ["A title is required before approving."];

        if (draft.Organization.Length > 200)
            errors["organization"] = ["Use at most 200 characters for the organization."];
        else if (approve && draft.Organization.Length == 0)
            errors["organization"] = ["An organization is required before approving."];

        if (draft.Start is { } start && draft.End is { } end && end < start)
            errors["end"] = ["End must be on or after Start."];
        if (draft.Bullets.Length > 20 || draft.Bullets.Any(bullet => bullet.Length > 500))
            errors["bullets"] = ["Use up to 20 bullets, with at most 500 characters each."];
        return errors;
    }

    private static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private sealed record ExperienceRenderRequest(
        string? Title, string? Organization, DateOnly? Start, DateOnly? End, string?[]? Bullets, bool Approve)
    {
        public ExperienceRenderFields Normalize() => new(
            Title?.Trim() ?? "", Organization?.Trim() ?? "", Start, End,
            Bullets?.Where(bullet => !string.IsNullOrWhiteSpace(bullet)).Select(bullet => bullet!.Trim()).ToArray() ?? []);
    }
}
