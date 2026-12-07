using System;

namespace Pulse.Contracts.Contracts;

public sealed record ContradictionAnalysisResult(
    bool HasContradiction,
    string Severity,
    string AgentSays,
    string ActualFact,
    string VerbatimQuote,
    string ProposedPatch,
    int TokensUsed
);