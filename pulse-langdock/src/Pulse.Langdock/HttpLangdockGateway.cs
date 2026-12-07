using System.Net.Http.Json;
using System.Text.Json;
using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;

namespace Pulse.Langdock;

public sealed class HttpLangdockGateway(HttpClient httpClient, LangdockOptions options) : ILangdockGateway
{
    public async Task<ContradictionAnalysisResult> CheckContradictionAsync(
        AgentRecord agent,
        ContextItem contextItem,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Langdock:ApiKey is missing. Set it via dotnet user-secrets or set Langdock:UseMockGateway to true.");
        }

        var payload = new
        {
            model = options.Model,
            temperature = 0.1,
            response_format = new { type = "json_object" },
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = """
                    You are Pulse, an enterprise workspace drift and contradiction detector.
                    Compare the assistant's current instructions against a new company update (which may be in English or German).
                    Return ONLY a valid JSON object with these exact keys:
                    {
                      "hasContradiction": boolean,
                      "severity": "Critical" | "High" | "Medium" | "Low",
                      "agentSays": "what the assistant currently states",
                      "actualFact": "what the new update actually requires",
                      "verbatimQuote": "exact short quote from the update proving the conflict",
                      "proposedPatch": "rewritten assistant instruction resolving the conflict"
                    }
                    """
                },
                new
                {
                    role = "user",
                    content = $"""
                    Assistant Name: {agent.Name}
                    Current Assistant Instructions:
                    {agent.CurrentInstructions}

                    New Source ({contextItem.SourceType} - {contextItem.Title}):
                    {contextItem.Content}
                    """
                }
            }
        };

        using var response = await httpClient.PostAsJsonAsync("chat/completions", payload, ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct);

        var root = doc.RootElement;

        var totalTokens = root.TryGetProperty("usage", out var usage) &&
                          usage.TryGetProperty("total_tokens", out var tokensProp)
            ? tokensProp.GetInt32()
            : 0;

        var messageContent = root
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "{}";

        using var resultDoc = JsonDocument.Parse(messageContent);
        var obj = resultDoc.RootElement;

        return new ContradictionAnalysisResult(
            HasContradiction: obj.TryGetProperty("hasContradiction", out var hc) && hc.GetBoolean(),
            Severity: GetStringOrDefault(obj, "severity", "High"),
            AgentSays: GetStringOrDefault(obj, "agentSays", agent.CurrentInstructions),
            ActualFact: GetStringOrDefault(obj, "actualFact", string.Empty),
            VerbatimQuote: GetStringOrDefault(obj, "verbatimQuote", string.Empty),
            ProposedPatch: GetStringOrDefault(obj, "proposedPatch", agent.CurrentInstructions),
            TokensUsed: totalTokens
        );
    }

    private static string GetStringOrDefault(JsonElement element, string propertyName, string fallback)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? fallback
            : fallback;
    }
}