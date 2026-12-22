using Azure.Identity;
using Lab.Checks;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

// CORS for the Vite dev server only.
const string DevCors = "ViteDevServer";
builder.Services.AddCors(o => o.AddPolicy(DevCors, p => p
    .WithOrigins("http://localhost:5173")
    .WithMethods("GET")
    .AllowAnyHeader()));

builder.Services.AddSingleton(new DefaultAzureCredential());

var app = builder.Build();
app.UseCors(DevCors);

app.MapGet("/", () => "Lab.Api is running. Endpoints are added lab by lab.");

// Runs the same four checks as tools/CheckEnv. Returns [{name, ok, detail}].
app.MapGet("/api/health", async (IConfiguration config, DefaultAzureCredential credential, CancellationToken ct) =>
    Results.Ok((await HealthChecks.RunAllAsync(key => config[key], credential, ct))
        .Select(r => new { name = r.Name, ok = r.Ok, detail = r.Detail })));

app.Run();
