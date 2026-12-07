using System.Text.RegularExpressions;
using Pulse.Contracts.Contracts;
using Pulse.Contracts.Models;

namespace Pulse.Langdock;

public sealed class MockLangdockGateway : ILangdockGateway
{
    public Task<ContradictionAnalysisResult> CheckContradictionAsync(
        AgentRecord agent,
        ContextItem contextItem,
        CancellationToken ct = default)
    {
        var content = contextItem.Content;
        var isRestrictedBlindSpot =
            contextItem.AccessLevel.Equals("restricted", StringComparison.OrdinalIgnoreCase) &&
            !agent.AccessLevel.Equals("restricted", StringComparison.OrdinalIgnoreCase);

        var defaultSeverity = isRestrictedBlindSpot ? "Critical" : "High";

        // Scenario 1: Travel policy hotel cap lowered from EUR 150 to EUR 120
        if (agent.Topic.Equals("travel", StringComparison.OrdinalIgnoreCase) &&
            (content.Contains("120", StringComparison.OrdinalIgnoreCase) ||
             content.Contains("herabgesetzt", StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new ContradictionAnalysisResult(
                HasContradiction: true,
                Severity: defaultSeverity,
                AgentSays: agent.CurrentInstructions,
                ActualFact: "Updated Reisekostenrichtlinie lowers the European hotel reimbursement cap to EUR 120 per night.",
                VerbatimQuote: ExtractQuote(content, "120"),
                ProposedPatch: "Employees may book hotels up to EUR 120 per night in European cities (per updated Q4 travel policy).",
                TokensUsed: 385
            ));
        }

        // Scenario 2: Legal/Product meeting changes SLA guarantee from 99.95% / 2h to 99.9% / 4h
        if (agent.Topic.Equals("sla", StringComparison.OrdinalIgnoreCase) &&
            (content.Contains("99.9%", StringComparison.OrdinalIgnoreCase) ||
             content.Contains("4-hour", StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new ContradictionAnalysisResult(
                HasContradiction: true,
                Severity: "Critical",
                AgentSays: agent.CurrentInstructions,
                ActualFact: "Meeting decision caps standard Enterprise SLA at 99.9% monthly uptime and 4-hour P1 response.",
                VerbatimQuote: ExtractQuote(content, "99.9%"),
                ProposedPatch: "Enterprise SLA guarantees 99.9% monthly uptime with 4-hour P1 response.",
                TokensUsed: 410
            ));
        }

        // Scenario 3: GDPR prompt & chat retention reduced from 90 days to 14 days
        if (agent.Topic.Equals("compliance", StringComparison.OrdinalIgnoreCase) &&
            (content.Contains("14 days", StringComparison.OrdinalIgnoreCase) ||
             content.Contains("GDPR", StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new ContradictionAnalysisResult(
                HasContradiction: true,
                Severity: defaultSeverity,
                AgentSays: agent.CurrentInstructions,
                ActualFact: "Updated Data Governance memo reduces customer support prompt and output retention to 14 days under GDPR rules.",
                VerbatimQuote: ExtractQuote(content, "14 days"),
                ProposedPatch: "Customer support prompts and outputs are retained for 14 days to satisfy GDPR minimization rules.",
                TokensUsed: 365
            ));
        }

        // Scenario 4: Restricted Q4 Deal Desk discount cap lowered from 20% to 10%
        if (agent.Topic.Equals("pricing", StringComparison.OrdinalIgnoreCase) &&
            (content.Contains("10%", StringComparison.OrdinalIgnoreCase) ||
             content.Contains("VP Finance", StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(new ContradictionAnalysisResult(
                HasContradiction: true,
                Severity: "Critical",
                AgentSays: agent.CurrentInstructions,
                ActualFact: "Confidential Deal Desk policy caps rep-approved enterprise discounts at 10% unless VP Finance signs off.",
                VerbatimQuote: ExtractQuote(content, "10%"),
                ProposedPatch: "Sales representatives may approve standard enterprise discounts up to 10%; discounts above 10% require VP Finance sign-off.",
                TokensUsed: 395
            ));
        }

        // Scenario 5: Generic numeric policy fallback for custom live edits in the UI form
        var contextNumbers = Regex.Matches(content, @"\b\d+(?:\.\d+)?\s*(?:%|days?|hours?|eur|usd|€|\$)\b", RegexOptions.IgnoreCase)
            .Select(m => m.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var agentNumbers = Regex.Matches(agent.CurrentInstructions, @"\b\d+(?:\.\d+)?\s*(?:%|days?|hours?|eur|usd|€|\$)\b", RegexOptions.IgnoreCase)
            .Select(m => m.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (contextNumbers.Count > 0 && agentNumbers.Count > 0 &&
            !contextNumbers.Intersect(agentNumbers, StringComparer.OrdinalIgnoreCase).Any())
        {
            var oldVal = agentNumbers[0];
            var newVal = contextNumbers[0];
            var patched = Regex.Replace(agent.CurrentInstructions, Regex.Escape(oldVal), newVal, RegexOptions.IgnoreCase);

            return Task.FromResult(new ContradictionAnalysisResult(
                HasContradiction: true,
                Severity: defaultSeverity,
                AgentSays: agent.CurrentInstructions,
                ActualFact: $"Updated policy revises {oldVal} to {newVal}.",
                VerbatimQuote: ExtractQuote(content, newVal),
                ProposedPatch: patched,
                TokensUsed: 350
            ));
        }

        return Task.FromResult(new ContradictionAnalysisResult(
            HasContradiction: false,
            Severity: "Low",
            AgentSays: agent.CurrentInstructions,
            ActualFact: "No contradiction found between agent instructions and incoming update.",
            VerbatimQuote: string.Empty,
            ProposedPatch: agent.CurrentInstructions,
            TokensUsed: 150
        ));
    }

    private static string ExtractQuote(string text, string keyword)
    {
        var idx = text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
        {
            return text.Length > 140 ? text[..140].Trim() : text.Trim();
        }

        var start = Math.Max(0, idx - 50);
        var length = Math.Min(text.Length - start, 160);
        return text.Substring(start, length).Trim();
    }
}