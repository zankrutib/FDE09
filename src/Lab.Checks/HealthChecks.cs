using Azure.AI.OpenAI;
using Azure.Core;
using Azure.Search.Documents.Indexes;
using Npgsql;
using OpenAI.Chat;

namespace Lab.Checks;

/// <summary>Result of one environment check. Never contains secrets or tokens.</summary>
public sealed record CheckResult(string Name, bool Ok, string Detail);

/// <summary>
/// The four smoke-test checks shared by tools/CheckEnv and the /api/health endpoint.
/// Settings are read through <paramref name="setting"/> (a "Section:Key" lookup) and
/// every call is authenticated with the supplied credential. No API keys.
/// </summary>
public static class HealthChecks
{
    public static async Task<IReadOnlyList<CheckResult>> RunAllAsync(
        Func<string, string?> setting, TokenCredential credential, CancellationToken ct = default)
    {
        string Get(string key) =>
            setting(key) is { Length: > 0 } v ? v : throw new InvalidOperationException($"missing setting {key}");

        AzureOpenAIClient? openAi = null;
        AzureOpenAIClient OpenAi() =>
            openAi ??= new AzureOpenAIClient(new Uri(Get("AzureOpenAI:Endpoint")), credential);

        var results = new List<CheckResult>
        {
            await RunAsync("chat", async () =>
            {
                var chat = OpenAi().GetChatClient(Get("AzureOpenAI:ChatDeployment"));
                ChatCompletion r = await chat.CompleteChatAsync(
                    [new UserChatMessage("Reply with exactly one word: hello")], cancellationToken: ct);
                return $"{r.Content[0].Text.Trim().Length} chars received";
            }),
            await RunAsync("embeddings", async () =>
            {
                var emb = OpenAi().GetEmbeddingClient(Get("AzureOpenAI:EmbeddingDeployment"));
                var r = await emb.GenerateEmbeddingAsync("chest pain", cancellationToken: ct);
                return $"vector length {r.Value.ToFloats().Length}";
            }),
            await RunAsync("postgres", async () =>
            {
                var token = await credential.GetTokenAsync(
                    new TokenRequestContext(["https://ossrdbms-aad.database.windows.net/.default"]), ct);
                var csb = new NpgsqlConnectionStringBuilder
                {
                    Host = Get("Postgres:Host"),
                    Database = Get("Postgres:Database"),
                    Username = Get("Postgres:User"),
                    Password = token.Token,
                    SslMode = SslMode.Require
                };
                await using var conn = new NpgsqlConnection(csb.ConnectionString);
                await conn.OpenAsync(ct);
                await using (var one = new NpgsqlCommand("SELECT 1", conn))
                    await one.ExecuteScalarAsync(ct);
                var exts = new List<string>();
                await using (var cmd = new NpgsqlCommand("SELECT extname FROM pg_extension", conn))
                await using (var rd = await cmd.ExecuteReaderAsync(ct))
                    while (await rd.ReadAsync(ct)) exts.Add(rd.GetString(0));
                if (!exts.Contains("vector"))
                    throw new InvalidOperationException("connected, but the 'vector' extension is not installed");
                return "SELECT 1 ok, vector extension installed";
            }),
            await RunAsync("search", async () =>
            {
                var client = new SearchIndexClient(new Uri(Get("Search:Endpoint")), credential);
                var count = 0;
                await foreach (var _ in client.GetIndexNamesAsync(ct)) count++;
                return $"{count} index(es) listed";
            })
        };
        return results;
    }

    private static async Task<CheckResult> RunAsync(string name, Func<Task<string>> run)
    {
        try
        {
            return new CheckResult(name, true, await run());
        }
        catch (Exception ex)
        {
            var reason = ex.Message.ReplaceLineEndings(" ");
            if (reason.Length > 120) reason = reason[..120] + "...";
            return new CheckResult(name, false, reason);
        }
    }
}
