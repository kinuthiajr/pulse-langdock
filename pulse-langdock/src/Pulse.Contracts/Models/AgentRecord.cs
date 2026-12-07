using System;

namespace Pulse.Contracts.Models;

public sealed class AgentRecord
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Topic { get; set; } = "general";
    public string AccessLevel { get; set; } = "internal"; // e.g., "internal", "restricted"
    public string CurrentInstructions { get; set; } = string.Empty;
}