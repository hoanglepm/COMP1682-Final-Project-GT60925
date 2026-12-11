using Microsoft.Identity.Web;
using SecurePR.Api.Middleware;
using SecurePR.Application.Pipeline;
using SecurePR.Application.Pipeline.Stages;
using SecurePR.Application.Queue;
using SecurePR.Application.Services;
using SecurePR.Core;
using SecurePR.Infrastructure.AI;
using SecurePR.Infrastructure.GitHub;
using SecurePR.Infrastructure.Persistence;
using SecurePR.Infrastructure.Rag;

var builder = WebApplication.CreateBuilder(args);

// Settings
var settings = new AppSettings();
builder.Configuration.GetSection("SecurePR").Bind(settings);
// Also bind from env vars with the same names
foreach (var prop in typeof(AppSettings).GetProperties())
{
    var envKey = prop.Name.ToUpperInvariant();
    var val = Environment.GetEnvironmentVariable(envKey);
    if (val != null)
    {
        try { prop.SetValue(settings, Convert.ChangeType(val, prop.PropertyType)); } catch { }
    }
}
builder.Services.AddSingleton(settings);

// Infrastructure
builder.Services.AddSingleton<HostService>();
builder.Services.AddSingleton<OpenAiClient>();
builder.Services.AddSingleton<RagStore>();
builder.Services.AddSingleton<JobStore>();
builder.Services.AddSingleton<RepoStore>();

// Application
builder.Services.AddSingleton<IngestService>();
builder.Services.AddSingleton<RagService>();
builder.Services.AddSingleton<RepoService>();

// Pipeline
builder.Services.AddTransient<FetchDiffStage>();
builder.Services.AddTransient<AnalyzeStage>();
builder.Services.AddTransient<AggregateStage>();
builder.Services.AddTransient<PublishStage>();
builder.Services.AddTransient<PipelineOrchestrator>();

// Queue (hosted background service)
builder.Services.AddSingleton<InProcQueue>();
builder.Services.AddSingleton<IQueue>(sp => sp.GetRequiredService<InProcQueue>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<InProcQueue>());

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower;
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

var skipAuth = string.Equals(Environment.GetEnvironmentVariable("SKIP_AUTH"), "true", StringComparison.OrdinalIgnoreCase);
if (skipAuth)
{
    // Local dev: accept any request without a token.
    builder.Services.AddAuthentication("LocalDev")
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
                   SecurePR.Api.Middleware.LocalDevAuthHandler>("LocalDev", _ => { });
}
else
{
    builder.Services.AddMicrosoftIdentityWebApiAuthentication(builder.Configuration, "AzureAd");
}
builder.Services.AddAuthorization();

var allowedOrigins = (Environment.GetEnvironmentVariable("FRONTEND_URL") ?? "http://localhost:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseMiddleware<RawBodyMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
