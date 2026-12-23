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
        var text = request.Text?.Trim();
        if (Validate(text) is { } problem)
            return problem;

        var created = await notes.CreateAsync(new WorkNote { Text = text! }, UserId(user), ct);
        return Results.CreatedAtRoute(GetByIdRoute, new { id = created.Id }, ToResponse(created));
    }

    private static async Task<IResult> UpdateAsync(
        int id, WorkNoteRequest request, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct)
    {
        var text = request.Text?.Trim();
        if (Validate(text) is { } problem)
            return problem;

        var updated = await notes.UpdateAsync(id, new WorkNote { Text = text! }, UserId(user), ct);
        return updated is null ? Results.NotFound() : Results.Ok(ToResponse(updated));
    }

    private static async Task<IResult> DeleteAsync(
        int id, ClaimsPrincipal user, ICrudService<WorkNote> notes, CancellationToken ct) =>
        await notes.DeleteAsync(id, UserId(user), ct) ? Results.NoContent() : Results.NotFound();

    private static IResult? Validate(string? text)
    {
        var error = text switch
        {
            null or "" => "Write something before saving.",
            { Length: > WorkNote.MaxTextLength } => $"Use at most {WorkNote.MaxTextLength:N0} characters.",
            _ => null
        };
        return error is null ? null : Results.ValidationProblem(new Dictionary<string, string[]> { ["text"] = [error] });
    }

    internal static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static WorkNoteResponse ToResponse(WorkNote note) => new(note.Id, note.Text);
}

internal sealed record WorkNoteRequest(string? Text);
internal sealed record WorkNoteResponse(int Id, string Text);
