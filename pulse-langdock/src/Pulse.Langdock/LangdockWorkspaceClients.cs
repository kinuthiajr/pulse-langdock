using System.Net.Http.Json;
using System.Text.Json;
using Pulse.Contracts.Contracts;

namespace Pulse.Langdock;

public sealed class MockLangdockWorkspaceClient : ILangdockWorkspaceClient
{
    public Task<IReadOnlyList<ExternalAgentDto>> ListAgentsAsync(CancellationToken ct = default)
    {
        IReadOnlyList<ExternalAgentDto> agents =
        [
            new(
                ExternalId: "ld-agent-travel-01",
                Name: "Employee Travel & Expense Assistant",
                Instructions: "Employees may book hotels up to EUR 150 per night in European cities.",
                Topic: "travel",
                AccessLevel: "internal"
            ),
            new(
                ExternalId: "ld-agent-sla-01",
                Name: "Customer SLA & Support Assistant",
                Instructions: "Enterprise SLA guarantees 99.95% monthly uptime with 2-hour P1 response.",
                Topic: "sla",
                AccessLevel: "internal"
            )
        ];

        return Task.FromResult(agents);
    }

    public Task<IReadOnlyList<KnowledgeFileDto>> ListKnowledgeFilesAsync(string folderId, CancellationToken ct = default)
    {
        IReadOnlyList<KnowledgeFileDto> files =
        [
            new(
                FileId: "ld-file-travel-q4",
                FolderId: folderId,
                Name: "Reisekostenrichtlinie_Q4.md",
                Content: "Aktualisierung Q4: Ab sofort wird das Hotel-Limit auf EUR 120 pro Nacht in europäischen Städten herabgesetzt.",
                AccessLevel: "internal"
            )
        ];

        return Task.FromResult(files);
    }
}

public sealed class HttpLangdockWorkspaceClient(HttpClient httpClient, LangdockOptions options) : ILangdockWorkspaceClient
{
    public async Task<IReadOnlyList<ExternalAgentDto>> ListAgentsAsync(CancellationToken ct = default)
    {
        EnsureApiKey();

        // Langdock Agent API: GET /agents (adjust base URL/path if your workspace uses a regional or versioned host)
        using var response = await httpClient.GetAsync("agents", ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct);

        var list = new List<ExternalAgentDto>();
        JsonElement itemsArray = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement
            : doc.RootElement.TryGetProperty("data", out var dataProp) && dataProp.ValueKind == JsonValueKind.Array
                ? dataProp
                : default;

        if (itemsArray.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var item in itemsArray.EnumerateArray())
        {
            var id = GetString(item, "id") ?? Guid.NewGuid().ToString();
            var name = GetString(item, "name") ?? "Langdock Agent";
            var instructions = GetString(item, "instruction")
                ?? GetString(item, "instructions")
                ?? string.Empty;

            list.Add(new ExternalAgentDto(
                ExternalId: id,
                Name: name,
                Instructions: instructions,
                Topic: InferTopic(name, instructions),
                AccessLevel: "internal"
            ));
        }

        return list;
    }

    public async Task<IReadOnlyList<KnowledgeFileDto>> ListKnowledgeFilesAsync(string folderId, CancellationToken ct = default)
    {
        EnsureApiKey();

        // Langdock Knowledge Folder API: GET /knowledge/{folderId}/list
        using var response = await httpClient.GetAsync($"knowledge/{folderId}/list", ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct);

        var files = new List<KnowledgeFileDto>();
        JsonElement filesArray = doc.RootElement.TryGetProperty("files", out var filesProp) && filesProp.ValueKind == JsonValueKind.Array
            ? filesProp
            : doc.RootElement.ValueKind == JsonValueKind.Array
                ? doc.RootElement
                : default;

        if (filesArray.ValueKind != JsonValueKind.Array)
        {
            return files;
        }

        foreach (var file in filesArray.EnumerateArray())
        {
            var fileId = GetString(file, "id") ?? Guid.NewGuid().ToString();
            var name = GetString(file, "name") ?? "untitled-doc";
            // Depending on endpoint schema, content may be in "content"/"text" or require a follow-up fetch/search
            var content = GetString(file, "content")
                ?? GetString(file, "text")
                ?? $"Synced knowledge file '{name}' (id: {fileId}).";

            files.Add(new KnowledgeFileDto(
                FileId: fileId,
                FolderId: folderId,
                Name: name,
                Content: content,
                AccessLevel: "internal"
            ));
        }

        return files;
    }

    private void EnsureApiKey()
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Langdock:ApiKey is missing. Set it via dotnet user-secrets or set Langdock:UseMockGateway to true.");
        }
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static string InferTopic(string name, string instructions)
    {
        var combined = $"{name} {instructions}".ToLowerInvariant();
        if (combined.Contains("travel") || combined.Contains("hotel") || combined.Contains("reise"))
            return "travel";
        if (combined.Contains("sla") || combined.Contains("uptime"))
            return "sla";
        return "general";
    }
}