using System;

namespace Pulse.Contracts.Models;

public sealed class ContextItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public SourceType SourceType { get; set; }
    public string Topic { get; set; } = "general";
    public string AccessLevel { get; set; } = "internal";
    public string Content { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
