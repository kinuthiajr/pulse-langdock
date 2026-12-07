namespace Pulse.Contracts.Models;

public sealed class ScenarioTemplate
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Badge { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public SourceType SourceType { get; set; } = SourceType.PolicyDocument;
    public string Topic { get; set; } = "general";
    public string AccessLevel { get; set; } = "internal";
    public string Content { get; set; } = string.Empty;
}