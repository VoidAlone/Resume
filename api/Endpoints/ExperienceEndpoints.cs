using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Resume.DTOs;
using Resume.Services;

namespace Resume.Endpoints;

public static class ExperienceEndpoints
{
    public static RouteGroupBuilder MapExperienceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/experiences").WithTags("Experiences").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            if (context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) is null)
                return Results.Unauthorized();

            context.HttpContext.Response.Headers.CacheControl = "no-store";

            var request = context.Arguments.OfType<ExperienceRequest>().FirstOrDefault();
            if (request is not null)
            {
                var results = new List<ValidationResult>();
                if (!Validator.TryValidateObject(request, new ValidationContext(request), results, true))
                {
                    var errors = results.SelectMany(result => result.MemberNames.Select(member =>
                        (Member: member, Message: result.ErrorMessage!)))
                        .GroupBy(x => x.Member)
                        .ToDictionary(x => x.Key, x => x.Select(error => error.Message).ToArray());
                    return Results.ValidationProblem(errors);
                }
            }
            return await next(context);
        });

        group.MapGet("/", async (ClaimsPrincipal user, ExperienceService service, CancellationToken ct) =>
            Results.Ok(await service.GetAllAsync(UserId(user), ct)));

        group.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, ExperienceService service, CancellationToken ct) =>
        {
            var entry = await service.GetByIdAsync(id, UserId(user), ct);
            return entry is null ? Results.NotFound() : Results.Ok(entry);
        });

        group.MapPost("/", async (ExperienceRequest request, ClaimsPrincipal user, ExperienceService service, CancellationToken ct) =>
        {
            var entry = await service.CreateAsync(request, UserId(user), ct);
            return Results.Created($"/api/experiences/{entry.Id}", entry);
        });

        group.MapPut("/{id:int}", async (int id, ExperienceRequest request, ClaimsPrincipal user, ExperienceService service, CancellationToken ct) =>
        {
            var entry = await service.UpdateAsync(id, request, UserId(user), ct);
            return entry is null ? Results.NotFound() : Results.Ok(entry);
        });

        group.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, ExperienceService service, CancellationToken ct) =>
            await service.DeleteAsync(id, UserId(user), ct) ? Results.NoContent() : Results.NotFound());

        group.MapExperienceRenderEndpoints();
        return group;
    }

    private static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
