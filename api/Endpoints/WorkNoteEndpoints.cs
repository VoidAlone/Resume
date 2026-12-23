using System.Security.Claims;
using Resume.Models.ResumeModels;
using Resume.Services;

namespace Resume.Endpoints;

internal static class WorkNoteEndpoints
{
    private const string GetByIdRoute = "WorkNote.GetById";

    public static void MapWorkNoteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/work-notes").WithTags("Work notes").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (http.User.FindFirstValue(ClaimTypes.NameIdentifier) is null)
                return Results.Unauthorized();

            http.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        group.MapGet("/", GetAllAsync);
        group.MapGet("/{id:int}", GetAsync).WithName(GetByIdRoute);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", DeleteAsync);
        group.MapWorkNoteBulletEndpoints();
    }

    private static async Task<IResult> GetAllAsync(
        ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct)
    {
        var entries = await notes.GetAllAsync(UserId(user), ct);
        return Results.Ok(entries.OrderByDescending(note => note.Id).Select(ToResponse));
    }

    private static async Task<IResult> GetAsync(
        int id, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct)
    {
        var entry = await notes.GetByIdAsync(id, UserId(user), ct);
        return entry is null ? Results.NotFound() : Results.Ok(ToResponse(entry));
    }

    private static async Task<IResult> CreateAsync(
        WorkNoteRequest request, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct)
    {
        var entry = Normalize(request);
        if (Validate(entry) is { } problem)
            return problem;

        var created = await notes.CreateAsync(entry, UserId(user), ct);
        return Results.CreatedAtRoute(GetByIdRoute, new { id = created.Id }, ToResponse(created));
    }

    private static async Task<IResult> UpdateAsync(
        int id, WorkNoteRequest request, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct)
    {
        var entry = Normalize(request);
        if (Validate(entry) is { } problem)
            return problem;

        var updated = await notes.UpdateAsync(id, entry, UserId(user), ct);
        return updated is null ? Results.NotFound() : Results.Ok(ToResponse(updated));
    }

    private static async Task<IResult> DeleteAsync(
        int id, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct) =>
        await notes.DeleteAsync(id, UserId(user), ct) ? Results.NoContent() : Results.NotFound();

    private static WorkNote Normalize(WorkNoteRequest request) => new()
    {
        Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim(),
        Text = request.Text?.Trim() ?? string.Empty
    };

    private static IResult? Validate(WorkNote note)
    {
        var errors = new Dictionary<string, string[]>();
        if (note.Title is { Length: > WorkNote.MaxTitleLength })
            errors["title"] = [$"Use at most {WorkNote.MaxTitleLength:N0} characters."];

        var textError = note.Text switch
        {
            "" => "Write something before saving.",
            { Length: > WorkNote.MaxTextLength } => $"Use at most {WorkNote.MaxTextLength:N0} characters.",
            _ => null
        };
        if (textError is not null)
            errors["text"] = [textError];
        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    internal static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static WorkNoteResponse ToResponse(WorkNote note) => new(note.Id, note.Text, note.Title);
}

internal sealed record WorkNoteRequest(string? Text, string? Title);
internal sealed record WorkNoteResponse(int Id, string Text, string? Title);
