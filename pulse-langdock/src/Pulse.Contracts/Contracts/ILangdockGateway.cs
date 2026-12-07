using System;
using Pulse.Contracts.Models;

namespace Pulse.Contracts.Contracts;

public interface ILangdockGateway
{
    Task<ContradictionAnalysisResult> CheckContradictionAsync(
        AgentRecord agent,
        ContextItem contextItem,
        CancellationToken ct = default);
}