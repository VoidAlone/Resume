using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.Endpoints;
using Resume.Models.ResumeModels;
using Resume.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
		options.UseSqlite(
			builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
	.AddIdentityApiEndpoints<User>()
	.AddEntityFrameworkStores<AppDbContext>();
builder.AddBrowserSessions();

builder.Services.AddAuthorization();

builder.Services.AddScoped(
		typeof(ICrudService<>),
		typeof(UserOwnedCrudService<>));
builder.Services.AddScoped<ExperienceService>();
builder.Services.AddScoped<ExperienceRenderService>();
builder.Services.AddScoped<ResumeExportService>();
builder.Services.AddScoped<WorkNoteBulletService>();
builder.Services.AddScoped<IEntityWriteRules<Course>, CourseWriteRules>();
builder.Services.AddOptions<OllamaOptions>().BindConfiguration("Ollama");
builder.Services.AddScoped<OllamaBulletSuggester>();
builder.Services.AddScoped<OllamaTitleSuggester>();
builder.Services.AddHttpClient<OllamaChatClient>("Ollama", client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
    client.MaxResponseContentBufferSize = 128 * 1024;
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false
    });

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await SeedUsers.InitializeAsync(db);
}

// Middleware
app.UseHttpsRedirection();
app.UseBrowserSessionProtection();
app.UseAuthentication();
app.UseAuthorization();

// Endpoints
var auth = app.MapGroup("/api/auth");
auth.MapIdentityApi<User>();
auth.MapBrowserSessions();
app.MapUserCrudRoutes();
app.MapExperienceEndpoints();
app.MapWorkNoteEndpoints();
app.MapResumeExport();

app.Run();

public partial class Program { }

