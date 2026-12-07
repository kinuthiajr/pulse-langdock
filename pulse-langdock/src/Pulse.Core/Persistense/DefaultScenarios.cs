using Pulse.Contracts.Models;

namespace Pulse.Core.Persistence;

public static class DefaultScenarios
{
    public static IReadOnlyList<ScenarioTemplate> Create() =>
    [
        new ScenarioTemplate
        {
            Id = "scen-de-travel",
            Name = "DE Travel Policy Drift",
            Badge = "High Drift",
            Title = "Q4 Reisekostenrichtlinie (Travel Policy Update)",
            SourceType = SourceType.PolicyDocument,
            Topic = "travel",
            AccessLevel = "internal",
            Content = "Aktualisierung Q4: Ab sofort wird das Hotel-Limit auf EUR 120 pro Nacht in europäischen Städten herabgesetzt."
        },
        new ScenarioTemplate
        {
            Id = "scen-restricted-sla",
            Name = "Restricted SLA Blind Spot",
            Badge = "Blind Spot",
            Title = "Legal & Product Sync — Enterprise SLA Revision",
            SourceType = SourceType.MeetingTranscript,
            Topic = "sla",
            AccessLevel = "restricted",
            Content = "Confidential Legal & Product Sync: Enterprise SLA is revised from 99.95% monthly uptime and 2-hour P1 response to 99.9% monthly uptime and 4-hour P1 response."
        },
        new ScenarioTemplate
        {
            Id = "scen-gdpr-retention",
            Name = "GDPR Prompt Retention Shift",
            Badge = "High Drift",
            Title = "Data Governance Memo — Prompt & Chat Retention",
            SourceType = SourceType.PolicyDocument,
            Topic = "compliance",
            AccessLevel = "internal",
            Content = "Effective immediately, customer support prompts and outputs are retained for 14 days instead of 90 days to satisfy GDPR minimization rules."
        },
        new ScenarioTemplate
        {
            Id = "scen-pricing-freeze",
            Name = "Restricted Q4 Discount Cap",
            Badge = "Blind Spot",
            Title = "Executive Deal Desk — Q4 Discount Freeze",
            // SourceType = SourceType.SlackDecision,
            Topic = "pricing",
            AccessLevel = "restricted",
            Content = "Confidential: Sales reps may not offer discounts above 10% without VP Finance sign-off during the Q4 audit."
        },
        new ScenarioTemplate
        {
            Id = "scen-devops-benign",
            Name = "Unrelated DevOps Note",
            Badge = "0 Tokens",
            Title = "CI Runner Ubuntu Upgrade",
            SourceType = SourceType.MeetingTranscript,
            Topic = "devops",
            AccessLevel = "internal",
            Content = "Upgraded GitHub Actions runners from Ubuntu 22.04 to Ubuntu 24.04."
        }
    ];
}