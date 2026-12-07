using Pulse.Contracts.Models;

namespace Pulse.Contracts.Contracts;

public sealed record ExternalAgentDto(
    string ExternalId,
    string Name,
    string Instructions,
    string Topic = "general",
    string AccessLevel = "internal"
);

public sealed record KnowledgeFileDto(
    string FileId,
    string FolderId,
    string Name,
    string Content,
    string AccessLevel = "internal"
);

public sealed record WorkspaceSyncResult(
    int AgentsSynced,
    int KnowledgeFilesIngested,
    int DuplicatesSkipped,
    int ConflictsFound
);

public interface ILangdockWorkspaceClient
{
    Task<IReadOnlyList<ExternalAgentDto>> ListAgentsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeFileDto>> ListKnowledgeFilesAsync(string folderId, CancellationToken ct = default);
}