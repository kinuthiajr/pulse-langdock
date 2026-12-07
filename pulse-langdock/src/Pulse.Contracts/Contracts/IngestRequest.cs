using System;
using Pulse.Contracts.Models;

namespace Pulse.Contracts.Contracts;

public sealed record IngestRequest(
    string Title,
    SourceType SourceType,
    string Topic,
    string AccessLevel,
    string Content
);

public sealed record IngestResult(
    ContextItem Item,
    bool IsDuplicate,
    int ConflictsFound
);