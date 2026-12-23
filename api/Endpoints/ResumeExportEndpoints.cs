using System.Security.Claims;
using Resume.Services;

namespace Resume.Endpoints;

internal static class ResumeExportEndpoints
{
    public static void MapResumeExport(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resumes/render", RenderAsync)
            .WithTags("Resume Export")
            .RequireAuthorization()
            .Produces(StatusCodes.Status200OK, contentType: "text/html")
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> RenderAsync(
        HttpContext context, ResumeExportService service, int contactId, int? profileId, int? workNoteId, CancellationToken ct)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Results.Unauthorized();

        var errors = new Dictionary<string, string[]>();
        if (contactId <= 0)
            errors[nameof(contactId)] = ["Select a contact using a positive ID."];
        if (profileId is <= 0)
            errors[nameof(profileId)] = ["Select a profile using a positive ID, or omit it."];
        if (workNoteId is <= 0)
            errors[nameof(workNoteId)] = ["Select a work note using a positive ID, or omit it."];
        if (errors.Count != 0)
            return Results.ValidationProblem(errors);

        var document = await service.LoadAsync(userId, contactId, profileId, workNoteId, ct);
        if (document is null)
            return Results.NotFound();
        if (string.IsNullOrWhiteSpace(document.Contact.FullName))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(contactId)] = ["The selected contact must have a full name."]
            });
        if (workNoteId.HasValue && document.ApprovedBullets.Count == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(workNoteId)] = ["Approve at least one bullet from the selected note before exporting."]
            });

        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Content-Security-Policy"] =
            "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.Content(ResumeHtmlRenderer.Render(document), "text/html; charset=utf-8");
    }
}
