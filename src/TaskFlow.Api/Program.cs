using System.Reflection;
using System.Text.Json.Serialization;
using TaskFlow.Api;
using TaskFlow.Identity;
using TaskFlow.Projects;
using TaskFlow.Workspaces;

var builder = WebApplication.CreateBuilder(args);

// The build starts the app without a database to generate openapi.json; its connection errors are only noise.
if (Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider")
{
    builder.Logging.ClearProviders();
}

// Browsers accept Secure cookies only over HTTPS, which local development does not use.
var cookieSecurity = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

builder.Services.AddIdentityModule(cookieSecurity);
builder.Services.AddWorkspacesModule();
builder.Services.AddProjectsModule();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "taskflow.antiforgery";
    options.Cookie.SecurePolicy = cookieSecurity;
});
builder.Services.AddProblemDetails();

// Without this, numbers may also be sent as text, and the web app's types would say so for every number.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddOpenApi();
builder.Services.AddApiRateLimits();
builder.AddTracing();

var app = builder.Build();

if (args is ["migrate"])
{
    await MigrateAsync(app.Services);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealth();
app.MapOpenApi();
app.MapIdentityModule();
app.MapWorkspacesModule();
app.MapProjectsModule();

await app.RunAsync();

public partial class Program
{
    /// <summary>Brings every module's schema up to date. Run as a separate step before a new version starts.</summary>
    public static async Task MigrateAsync(IServiceProvider services)
    {
        await services.MigrateIdentityAsync();
        await services.MigrateWorkspacesAsync();
        await services.MigrateProjectsAsync();
    }
}
