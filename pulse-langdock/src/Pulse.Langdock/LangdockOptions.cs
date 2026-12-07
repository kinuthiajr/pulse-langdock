namespace Pulse.Langdock;

public sealed class LangdockOptions
{
    public const string SectionName = "Langdock";

    public bool UseMockGateway { get; set; } = true;
    public string BaseUrl { get; set; } = "https://api.langdock.com/openai/eu/v1/";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4o-mini";
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
}