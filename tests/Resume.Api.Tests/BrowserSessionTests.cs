using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Net.Http.Headers;

namespace Resume.Api.Tests;

public sealed class BrowserSessionTests
{
    private const string SessionPath = "/api/auth/session";
    private const string LoginPath = "/api/auth/login?useCookies=true";
    private const string LogoutPath = "/api/auth/logout";
    private const string NotesPath = "/api/work-notes";

    [Fact]
    public async Task Persistent_cookie_survives_a_new_host_and_is_cleared_on_logout()
    {
        var location = Directory.CreateTempSubdirectory("resume-session-test-");
        try
        {
            var keyDirectory = location.CreateSubdirectory("keys");
            var connectionString = $"Data Source={Path.Combine(location.FullName, "resume.db")};Pooling=False";
            var jar = new CookieContainer();
            var credentials = new { email = "browser@example.com", password = "Test-password-123!" };

            using (var first = new ResumeApiFactory(connectionString: connectionString, keys: keyDirectory))
            using (var browser = first.CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler(jar)))
            {
                using var anonymous = await browser.GetAsync(SessionPath);
                Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
                using var registration = await browser.PostAsJsonAsync("/api/auth/register", credentials);
                registration.EnsureSuccessStatusCode();

                using var unmarkedLogin = await browser.PostAsJsonAsync(LoginPath, credentials);
                Assert.Equal(HttpStatusCode.Forbidden, unmarkedLogin.StatusCode);
                browser.DefaultRequestHeaders.Add("X-Resume-Request", "1");
                using var login = await browser.PostAsJsonAsync(LoginPath, credentials);
                login.EnsureSuccessStatusCode();
                Assert.Empty(await login.Content.ReadAsStringAsync());
                var cookie = SetCookieHeaderValue.Parse(Assert.Single(login.Headers.GetValues("Set-Cookie")));
                Assert.Equal("Resume.Session", cookie.Name.Value);
                Assert.True(cookie.HttpOnly);
                Assert.True(cookie.Secure);
                Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
                Assert.NotNull(cookie.Expires);

                using var note = await browser.PostAsJsonAsync(NotesPath, new { text = "Survives restart." });
                note.EnsureSuccessStatusCode();
            }

            Assert.NotEmpty(keyDirectory.GetFiles("key-*.xml"));
            using var restarted = new ResumeApiFactory(connectionString: connectionString, keys: keyDirectory);
            using var restored = restarted.CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler(jar));

            using var session = await restored.GetAsync(SessionPath);
            session.EnsureSuccessStatusCode();
            Assert.True(session.Headers.CacheControl?.NoStore);
            Assert.Equal(credentials.email, (await session.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
            Assert.Contains("Survives restart.", await restored.GetStringAsync(NotesPath));

            using var unmarkedWrite = await restored.PostAsJsonAsync(NotesPath, new { text = "Not saved." });
            Assert.Equal(HttpStatusCode.Forbidden, unmarkedWrite.StatusCode);
            using var unmarkedLogout = await restored.PostAsync(LogoutPath, null);
            Assert.Equal(HttpStatusCode.Forbidden, unmarkedLogout.StatusCode);
            restored.DefaultRequestHeaders.Add("X-Resume-Request", "1");
            using var logout = await restored.PostAsync(LogoutPath, null);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            using var afterLogout = await restored.GetAsync(SessionPath);
            Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
            using var privateNotes = await restored.GetAsync(NotesPath);
            Assert.Equal(HttpStatusCode.Unauthorized, privateNotes.StatusCode);
        }
        finally
        {
            location.Delete(recursive: true);
        }
    }
}
