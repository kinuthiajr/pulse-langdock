# Pulse — Agent Instruction Governance & Drift Detection

Pulse is a full-stack governance workbench built for enterprise multi-agent platforms (modeled on **Langdock**). It detects instruction drift, surfaces permission blind spots between restricted knowledge sources and internal agents, and generates one-click prompt patches with verbatim audit receipts.

## Why Pulse?

As enterprises scale custom AI agents across departments, static system prompts silently fall out of sync with evolving policies, meeting decisions, and restricted folders:
1. **Silent Instruction Drift:** A Q4 travel or GDPR retention policy updates, while agents continue quoting outdated rules.
2. **Permission Blind Spots:** A `restricted` legal or deal-desk decision changes operational rules, yet an `internal` agent cannot see the restricted folder—creating an unseen compliance gap.
3. **Token Waste on Continuous Monitoring:** Running full LLM reasoning over every document edit or Slack message burns tokens on duplicates and unrelated noise.

## Architecture

Pulse uses a two-tier **System 1 / System 2** triage pipeline backed by SQLite persistence and swappable Langdock EU API adapters:

* **System 1 (Fast, Zero-Reasoning Triage):**
  * **SHA-256 Deduplication:** Exact content matches hit the SQLite context cache and exit at `0` LLM tokens.
  * **Hybrid Semantic + Metadata Routing:** Combines embedding cosine similarity with explicit domain metadata matching to route updates (including cross-lingual DACH/EN policies) only to relevant agents.
* **System 2 (Contradiction Proof & Patching):**
  * Evaluates matched `(Agent, Context)` pairs for factual contradictions.
  * Escalates `restricted` source vs. `internal` agent mismatches to `Critical` blind-spot alerts.
  * Produces a verbatim source quote and a ready-to-apply instruction patch.
* **Human-in-the-Loop Workbench:**
  * **Pending / Resolved Queue:** Approve or dismiss patches with one click; approved patches immediately update live agent instructions and write immutable audit logs.

## Tech Stack

* **Backend:** .NET 10, ASP.NET Core Minimal APIs, Entity Framework Core + SQLite (`SqlitePulseStore`)
* **Frontend:** React, TypeScript, Tailwind CSS v4, Lucide Icons (`pulse-ui`)
* **Gateway Adapters:** Deterministic offline simulator (`UseMockGateway: true`) + Langdock EU OpenAI-compatible HTTP adapters (`HttpLangdockGateway`, `HttpLangdockEmbeddingGateway`, `HttpLangdockWorkspaceClient`)

## Quick Start

Runs out of the box in offline deterministic mode (`UseMockGateway: true`) with zero external API keys required.

### 1. Start the .NET API
```bash
dotnet run --project Pulse.Api
bun run dev 
