using Pulse.Contracts.Contracts;
using Pulse.Contracts.Extensions;
using Pulse.Contracts.Models;
using Pulse.Core.Extensions;
using Pulse.Core.Governance;
using Pulse.Core.Ingestion;
using Pulse.Core.Persistence;
using Pulse.Langdock;
using Pulse.Langdock.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDev", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddPulseContracts();
builder.Services.AddPulseCore(builder.Configuration);
builder.Services.AddPulseLangdock(builder.Configuration);

var app = builder.Build();

if (app.Services.GetService<SqlitePulseStore>() is { } sqliteStore)
{
    await sqliteStore.InitializeAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("ViteDev");

app.MapGet("/api/health", (LangdockOptions opts, IConfiguration config) => Results.Ok(new
{
    status = "healthy",
    mode = opts.UseMockGateway ? "mock" : "langdock-eu-live",
    persistence = config.GetValue("Persistence:UseSqlite", false) ? "sqlite" : "in-memory",
    model = opts.Model
}));

app.MapGet("/api/board", async (IPulseStore store, CancellationToken ct) =>
{
    var agents = await store.GetAgentsAsync(ct);
    var contextHistory = await store.GetContextHistoryAsync(ct);
    var conflicts = await store.GetConflictsAsync(ct);
    var auditLogs = await store.GetAuditLogsAsync(ct);
    var (tokensUsed, naiveBaseline) = await store.GetTokenTotalsAsync(ct);

    var saved = Math.Max(0, naiveBaseline - tokensUsed);
    var savingsPercent = naiveBaseline > 0
        ? Math.Round((double)saved / naiveBaseline * 100, 1)
        : 0;

    return Results.Ok(new
    {
        agents,
        contextHistory,
        conflicts,
        auditLogs,
        tokenStats = new
        {
            tokensUsed,
            naiveTokensBaseline = naiveBaseline,
            tokensSaved = saved,
            savingsPercent
        }
    });
});

app.MapPost("/api/agents", async (CreateAgentRequest request, IPulseStore store, CancellationToken ct) =>
{
    var agent = new AgentRecord
    {
        Name = request.Name.Trim(),
        Topic = request.Topic.Trim().ToLowerInvariant(),
        AccessLevel = string.IsNullOrWhiteSpace(request.AccessLevel)
            ? "internal"
            : request.AccessLevel.Trim().ToLowerInvariant(),
        CurrentInstructions = request.CurrentInstructions.Trim()
    };

    await store.AddOrUpdateAgentAsync(agent, ct);
    await store.AddAuditLogAsync(new AuditLogEntry
    {
        Action = "AgentRegistered",
        Detail = $"Registered assistant '{agent.Name}' (topic: {agent.Topic})."
    }, ct);

    return Results.Created($"/api/agents/{agent.Id}", agent);
});

app.MapPost("/api/ingest", async (IngestRequest request, IngestionService ingestion, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
    {
        return Results.BadRequest(new { error = "Title and Content are required." });
    }

    var result = await ingestion.IngestAsync(request, ct);
    return Results.Ok(result);
});

app.MapPost("/api/conflicts/{id:guid}/approve", async (Guid id, PatchService patchService, CancellationToken ct) =>
{
    var updated = await patchService.ApprovePatchAsync(id, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
});

app.MapPost("/api/conflicts/{id:guid}/dismiss", async (Guid id, DismissRequest? request, PatchService patchService, CancellationToken ct) =>
{
    var updated = await patchService.DismissConflictAsync(id, request?.Reason, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
});

app.MapPost("/api/reset", async (IPulseStore store, CancellationToken ct) =>
{
    await store.ResetAsync(ct);
    return Results.Ok(new { status = "reset" });
});

app.MapPost("/api/sync/langdock", async (
    SyncRequest? request,
    WorkspaceSyncService syncService,
    CancellationToken ct) =>
{
    var result = await syncService.SyncAsync(request?.KnowledgeFolderId, ct);
    return Results.Ok(result);
});

app.MapGet("/api/scenarios", async (IPulseStore store, CancellationToken ct) =>
{
    var scenarios = await store.GetScenarioTemplatesAsync(ct);
    return Results.Ok(scenarios);
});

app.Run();

public sealed record CreateAgentRequest(
    string Name,
    string Topic,
    string AccessLevel,
    string CurrentInstructions
);

public sealed record DismissRequest(string? Reason);
public sealed record SyncRequest(string? KnowledgeFolderId);
