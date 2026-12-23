using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Resume.Models.ResumeModels;

namespace Resume.Endpoints;

internal static class BrowserSessions
{
    private const string CookieName = "Resume.Session";
    private const string RequestHeader = "X-Resume-Request";

    internal static void AddBrowserSessions(this WebApplicationBuilder builder)
    {
        var protection = builder.Services.AddDataProtection().SetApplicationName("Resume");
        // By default ASP.NET Core keeps its key ring in the user's profile, outside the checkout.
        if (builder.Configuration["DataProtection:KeyDirectory"] is { Length: > 0 } path)
        {
            if (!Path.IsPathFullyQualified(path))
                throw new InvalidOperationException("DataProtection:KeyDirectory must be an absolute path outside the checkout.");
            protection.PersistKeysToFileSystem(new DirectoryInfo(path));
        }

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
    }

    internal static void UseBrowserSessionProtection(this WebApplication app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        if (!request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var hasCookie = request.Cookies.ContainsKey(CookieName);
        if (hasCookie || request.Path.StartsWithSegments("/api/auth"))
            context.Response.Headers.CacheControl = "no-store";

        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method)
            && (hasCookie || IsCookieLogin(request))
            && request.Headers[RequestHeader] != "1")
        {
            // The same-origin frontend can send this header; cross-origin forms can't
            // and cross-origin fetches would need a CORS preflight (not enabled).
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    });

    private static bool IsCookieLogin(HttpRequest request) =>
        request.Path.StartsWithSegments("/api/auth/login")
        && (IsTrue(request, "useCookies") || IsTrue(request, "useSessionCookies"));

    private static bool IsTrue(HttpRequest request, string key) =>
        bool.TryParse(request.Query[key], out var value) && value;

    internal static void MapBrowserSessions(this RouteGroupBuilder auth)
    {
        auth.MapGet("/session", async (HttpContext context, UserManager<User> users) =>
        {
            var session = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            var email = session.Principal is { } principal && await users.GetUserAsync(principal) is { } user
                ? user.Email : null;
            return email is null ? Results.Unauthorized() : Results.Ok(new { email });
        });

        auth.MapPost("/logout", async (HttpContext context) =>
        {
            if (context.Request.Headers[RequestHeader] != "1")
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });
    }
}
