using System;

namespace Pulse.Contracts.Models;

public sealed class ConflictCard
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid AgentId { get; init; }
    public string AgentName { get; set; } = string.Empty;
    public string SourceTitle { get; set; } = string.Empty;
    public string Severity { get; set; } = "High"; // Critical, High, Medium, Low
    public string AgentSays { get; set; } = string.Empty;
    public string ActualFact { get; set; } = string.Empty;
    public string VerbatimQuote { get; set; } = string.Empty;
    public string ProposedPatch { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Dismissed
    public int TokensUsed { get; set; }
    public int NaiveTokensSaved { get; set; }
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}