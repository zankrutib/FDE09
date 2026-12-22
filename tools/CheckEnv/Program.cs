using Azure.Identity;
using Lab.Checks;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.Local.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

// "Sign in as me": uses az login / VS Code / env identity. No keys anywhere.
var credential = new DefaultAzureCredential();

var results = await HealthChecks.RunAllAsync(key => config[key], credential);
foreach (var r in results)
    Console.WriteLine(r.Ok ? $"PASS {r.Name}: {r.Detail}" : $"FAIL {r.Name}: {r.Detail}");

return results.All(r => r.Ok) ? 0 : 1;
