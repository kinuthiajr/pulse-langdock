import { useCallback, useEffect, useState } from 'react';
import {
  AlertTriangle,
  Bot,
  CheckCircle2,
  Cpu,
  Database,
  FileText,
  FlaskConical,
  History,
  Loader2,
  Play,
  Quote,
  RefreshCw,
  RotateCcw,
  ShieldCheck,
  Sparkles,
  XCircle,
} from 'lucide-react';
import { pulseApi } from './api/pulseApi';
import type {
  BoardResponse,
  ConflictCard,
  HealthResponse,
  IngestRequest,
  ScenarioTemplate,
} from './types/pulse';

export default function App() {
  const [health, setHealth] = useState<HealthResponse | null>(null);
  const [board, setBoard] = useState<BoardResponse | null>(null);
  const [scenarios, setScenarios] = useState<ScenarioTemplate[]>([]);
  const [scenarioIndex, setScenarioIndex] = useState(0);
  const [queueTab, setQueueTab] = useState<'pending' | 'resolved'>('pending');

  const [banner, setBanner] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [syncing, setSyncing] = useState(false);

  // Ingestion form state (populated dynamically from SQLite scenarios)
  const [title, setTitle] = useState('');
  const [sourceType, setSourceType] = useState<number>(1);
  const [topic, setTopic] = useState('general');
  const [accessLevel, setAccessLevel] = useState<'internal' | 'restricted'>('internal');
  const [content, setContent] = useState('');

  const applyScenarioToForm = useCallback((scenario: ScenarioTemplate) => {
    setTitle(scenario.title);
    setSourceType(scenario.sourceType);
    setTopic(scenario.topic);
    setAccessLevel(scenario.accessLevel === 'restricted' ? 'restricted' : 'internal');
    setContent(scenario.content);
  }, []);

  const refreshBoard = useCallback(
    async (seedFormIfEmpty = false) => {
      try {
        setError(null);
        const [h, b, s] = await Promise.all([
          pulseApi.getHealth(),
          pulseApi.getBoard(),
          pulseApi.getScenarios(),
        ]);
        setHealth(h);
        setBoard(b);
        setScenarios(s);

        if (seedFormIfEmpty && s.length > 0) {
          applyScenarioToForm(s[0]);
        }
      } catch (err) {
        setError(
          err instanceof Error
            ? err.message
            : 'Could not connect to http://localhost:5176. Start Pulse.Api with `dotnet run`.'
        );
      } finally {
        setLoading(false);
      }
    },
    [applyScenarioToForm]
  );

  useEffect(() => {
    void refreshBoard(true);
  }, [refreshBoard]);

  const runIngest = async (payload: IngestRequest, busyKey = 'ingest') => {
    setBusyId(busyKey);
    setBanner(null);
    try {
      const res = await pulseApi.ingest(payload);
      await refreshBoard(false);
      if (res.isDuplicate) {
        setBanner('System 1 SHA-256 cache hit: duplicate content skipped at 0 LLM tokens.');
      } else if (res.conflictsFound > 0) {
        setQueueTab('pending');
        setBanner(
          `System 2 flagged ${res.conflictsFound} conflict(s). Review in Pending and click Approve Patch.`
        );
      } else {
        setBanner('System 1 triage complete: unrelated topic skipped at 0 reasoning tokens.');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Ingestion failed.');
    } finally {
      setBusyId(null);
    }
  };

  const handleFormSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await runIngest(
      {
        title: title.trim(),
        sourceType,
        topic: topic.trim() || 'general',
        accessLevel,
        content: content.trim(),
      },
      'form-ingest'
    );
  };

  const handleRunNextSqliteScenario = async () => {
    if (scenarios.length === 0) return;
    const selected = scenarios[scenarioIndex % scenarios.length];
    setScenarioIndex((prev) => prev + 1);
    applyScenarioToForm(selected);

    await runIngest(
      {
        title: selected.title,
        sourceType: selected.sourceType,
        topic: selected.topic,
        accessLevel: selected.accessLevel === 'restricted' ? 'restricted' : 'internal',
        content: selected.content,
      },
      selected.id
    );
  };

  const handleRunScenarioDirect = async (scenario: ScenarioTemplate) => {
    applyScenarioToForm(scenario);
    await runIngest(
      {
        title: scenario.title,
        sourceType: scenario.sourceType,
        topic: scenario.topic,
        accessLevel: scenario.accessLevel === 'restricted' ? 'restricted' : 'internal',
        content: scenario.content,
      },
      scenario.id
    );
  };

  const handleApprovePatch = async (conflict: ConflictCard) => {
    setBusyId(conflict.id);
    setBanner(null);
    try {
      await pulseApi.approveConflict(conflict.id);
      await refreshBoard(false);
      setBanner(
        `Approved patch for "${conflict.agentName}". Live instructions updated and moved to Resolved.`
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to approve patch.');
    } finally {
      setBusyId(null);
    }
  };

  const handleDismissPatch = async (conflict: ConflictCard) => {
    setBusyId(conflict.id);
    setBanner(null);
    try {
      await pulseApi.dismissConflict(conflict.id, 'Dismissed from Living Truth Board');
      await refreshBoard(false);
      setBanner(`Dismissed conflict for "${conflict.agentName}" and moved to Resolved.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to dismiss conflict.');
    } finally {
      setBusyId(null);
    }
  };

  const handleSync = async () => {
    setSyncing(true);
    setBanner(null);
    try {
      const result = await pulseApi.syncLangdock();
      await refreshBoard(false);
      setQueueTab('pending');
      setBanner(
        `Synced ${result.agentsSynced} agent(s), ingested ${result.knowledgeFilesIngested} file(s), found ${result.conflictsFound} conflict(s).`
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Langdock sync failed.');
    } finally {
      setSyncing(false);
    }
  };

  const handleReset = async () => {
    setBusyId('reset');
    setBanner(null);
    try {
      await pulseApi.resetDemo();
      setScenarioIndex(0);
      setQueueTab('pending');
      await refreshBoard(true);
      setBanner('Demo state reset to initial SQLite baseline.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Reset failed.');
    } finally {
      setBusyId(null);
    }
  };

  const pendingConflicts =
    board?.conflicts.filter((c) => c.status.toLowerCase() === 'pending') ?? [];
  const resolvedConflicts =
    board?.conflicts.filter((c) => c.status.toLowerCase() !== 'pending') ?? [];
  const visibleConflicts = queueTab === 'pending' ? pendingConflicts : resolvedConflicts;

  return (
    <div className="min-h-screen bg-[#F4F4F5] text-[#171920]">
      {/* Top Bar */}
      <header className="sticky top-0 z-20 border-b border-[#E2E5EC] bg-white/90 backdrop-blur">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-6 py-3.5">
          <div className="flex items-center gap-3">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#4068F8] text-white">
              <ShieldCheck className="h-5 w-5" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-base font-semibold tracking-tight">Pulse Governance</h1>
                <span className="rounded-full bg-[#F8F9FF] px-2.5 py-0.5 text-xs font-medium text-[#4068F8] ring-1 ring-[#9AADFE]/60">
                  Langdock Workbench
                </span>
              </div>
              <p className="text-xs text-[#66716F]">
                System 1 triage • System 2 contradiction proof • One-click instruction patches
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {health && (
              <span className="hidden rounded-full border border-[#E2E5EC] bg-[#F4F4F5] px-3 py-1 font-mono text-[11px] text-[#66716F] md:inline-block">
                {health.mode} • {health.persistence} • {health.model}
              </span>
            )}

            <button
              type="button"
              onClick={handleRunNextSqliteScenario}
              disabled={busyId !== null || scenarios.length === 0}
              className="inline-flex items-center gap-1.5 rounded-full border border-[#9AADFE] bg-[#F8F9FF] px-3.5 py-1.5 text-xs font-medium text-[#4068F8] transition hover:bg-[#EEF2FF] disabled:opacity-50"
            >
              <FlaskConical className="h-3.5 w-3.5" />
              Run Next Scenario ({(scenarioIndex % Math.max(scenarios.length, 1)) + 1}/
              {scenarios.length})
            </button>

            <button
              type="button"
              onClick={handleSync}
              disabled={syncing || busyId !== null}
              className="inline-flex items-center gap-1.5 rounded-full bg-[#4068F8] px-4 py-1.5 text-xs font-medium text-white transition hover:bg-[#3156E0] disabled:opacity-50"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${syncing ? 'animate-spin' : ''}`} />
              {syncing ? 'Syncing...' : 'Sync Langdock'}
            </button>

            <button
              type="button"
              onClick={handleReset}
              disabled={busyId !== null}
              className="inline-flex items-center gap-1.5 rounded-full border border-[#E2E5EC] bg-white px-3.5 py-1.5 text-xs font-medium text-[#171920] transition hover:bg-[#F4F4F5] disabled:opacity-50"
            >
              <RotateCcw className="h-3.5 w-3.5" />
              Reset
            </button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-7xl space-y-6 px-6 py-6">
        {error && (
          <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-xs text-rose-800">
            <strong>Error:</strong> {error}
          </div>
        )}

        {banner && (
          <div className="rounded-xl border border-[#9AADFE]/70 bg-[#F8F9FF] px-4 py-3 text-xs font-medium text-[#171920]">
            {banner}
          </div>
        )}

        {/* KPI Strip */}
        {board && (
          <section className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div className="rounded-2xl border border-[#9AADFE]/60 bg-gradient-to-br from-[#EEF2FF] to-white p-4">
              <div className="flex items-center justify-between text-xs font-medium text-[#4068F8]">
                <span>Token Savings</span>
                <Cpu className="h-4 w-4" />
              </div>
              <div className="mt-2 text-2xl font-semibold">{board.tokenStats.savingsPercent}%</div>
              <div className="mt-0.5 font-mono text-[11px] text-[#66716F]">
                {board.tokenStats.tokensSaved.toLocaleString()} tokens saved
              </div>
            </div>

            <div className="rounded-2xl border border-[#E2E5EC] bg-white p-4">
              <div className="flex items-center justify-between text-xs font-medium text-[#66716F]">
                <span>Pending Patches</span>
                <AlertTriangle className="h-4 w-4 text-amber-500" />
              </div>
              <div className="mt-2 text-2xl font-semibold">{pendingConflicts.length}</div>
              <div className="mt-0.5 text-[11px] text-[#66716F]">
                {resolvedConflicts.length} resolved • {board.conflicts.length} total
              </div>
            </div>

            <div className="rounded-2xl border border-[#E2E5EC] bg-white p-4">
              <div className="flex items-center justify-between text-xs font-medium text-[#66716F]">
                <span>Monitored Agents</span>
                <Bot className="h-4 w-4 text-[#4068F8]" />
              </div>
              <div className="mt-2 text-2xl font-semibold">{board.agents.length}</div>
              <div className="mt-0.5 text-[11px] text-[#66716F]">
                {board.contextHistory.length} sources indexed
              </div>
            </div>

            <div className="rounded-2xl bg-[#171920] p-4 text-white">
              <div className="flex items-center justify-between text-xs font-medium text-[#9AADFE]">
                <span>Audit Trail</span>
                <History className="h-4 w-4" />
              </div>
              <div className="mt-2 text-2xl font-semibold">{board.auditLogs.length}</div>
              <div className="mt-0.5 text-[11px] text-slate-300">
                SHA-256 + governance log entries
              </div>
            </div>
          </section>
        )}

        {/* Main Two-Column Workbench */}
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
          {/* Conflict & Patch Queue (7 cols) */}
          <section className="space-y-4 lg:col-span-7">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-3">
                <h2 className="text-base font-semibold">Conflict & Patch Queue</h2>
                <div className="inline-flex rounded-full border border-[#E2E5EC] bg-white p-0.5 text-xs">
                  <button
                    type="button"
                    onClick={() => setQueueTab('pending')}
                    className={`rounded-full px-3 py-1 font-medium transition ${
                      queueTab === 'pending'
                        ? 'bg-[#4068F8] text-white'
                        : 'text-[#66716F] hover:text-[#171920]'
                    }`}
                  >
                    Pending ({pendingConflicts.length})
                  </button>
                  <button
                    type="button"
                    onClick={() => setQueueTab('resolved')}
                    className={`rounded-full px-3 py-1 font-medium transition ${
                      queueTab === 'resolved'
                        ? 'bg-[#171920] text-white'
                        : 'text-[#66716F] hover:text-[#171920]'
                    }`}
                  >
                    Resolved ({resolvedConflicts.length})
                  </button>
                </div>
              </div>

              {loading && <span className="text-xs text-[#66716F]">Loading...</span>}
            </div>

            {visibleConflicts.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-[#CBD2E1] bg-white p-8 text-center">
                <p className="text-sm font-medium">
                  {queueTab === 'pending'
                    ? 'No pending conflicts in queue'
                    : 'No resolved conflicts yet'}
                </p>
                <p className="mt-1 text-xs text-[#66716F]">
                  {queueTab === 'pending'
                    ? 'Click Run on any scenario in the SQLite Scenario Library or Run Next Scenario in the header to evaluate drift.'
                    : 'Approve or dismiss a pending conflict to see its audit record here.'}
                </p>
              </div>
            ) : (
              visibleConflicts.map((conflict) => {
                const statusLower = conflict.status.toLowerCase();
                const isApproved = statusLower === 'approved';
                const isDismissed = statusLower === 'dismissed';
                const isBusy = busyId === conflict.id;

                return (
                  <article
                    key={conflict.id}
                    className="rounded-2xl border border-[#E2E5EC] bg-white p-5 shadow-2xs"
                  >
                    <div className="flex flex-wrap items-start justify-between gap-3">
                      <div>
                        <div className="flex items-center gap-2">
                          <span
                            className={`rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ${
                              conflict.severity === 'Critical'
                                ? 'bg-rose-50 text-rose-700 ring-rose-200'
                                : 'bg-amber-50 text-amber-800 ring-amber-200'
                            }`}
                          >
                            {conflict.severity}
                          </span>
                          <span
                            className={`rounded-full px-2.5 py-0.5 text-xs font-medium ${
                              isApproved
                                ? 'bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200'
                                : isDismissed
                                  ? 'bg-slate-100 text-slate-600 ring-1 ring-slate-200'
                                  : 'bg-[#F8F9FF] text-[#4068F8] ring-1 ring-[#9AADFE]/60'
                            }`}
                          >
                            {conflict.status}
                          </span>
                        </div>
                        <h3 className="mt-2 text-sm font-semibold">{conflict.agentName}</h3>
                        <p className="text-xs text-[#66716F]">Source: {conflict.sourceTitle}</p>
                      </div>

                      <div className="flex items-center gap-2">
                        {isApproved ? (
                          <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-3.5 py-1.5 text-xs font-medium text-emerald-700">
                            <CheckCircle2 className="h-3.5 w-3.5" />
                            Patch Applied
                          </span>
                        ) : isDismissed ? (
                          <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-3.5 py-1.5 text-xs font-medium text-slate-600">
                            <XCircle className="h-3.5 w-3.5" />
                            Dismissed
                          </span>
                        ) : (
                          <>
                            <button
                              type="button"
                              disabled={isBusy}
                              onClick={() => handleDismissPatch(conflict)}
                              className="rounded-full border border-[#E2E5EC] bg-white px-3 py-1.5 text-xs font-medium text-[#66716F] hover:bg-[#F4F4F5] disabled:opacity-50"
                            >
                              Dismiss
                            </button>
                            <button
                              type="button"
                              disabled={isBusy}
                              onClick={() => handleApprovePatch(conflict)}
                              className="inline-flex items-center gap-1.5 rounded-full bg-[#4068F8] px-4 py-1.5 text-xs font-semibold text-white shadow-2xs hover:bg-[#3156E0] disabled:opacity-50"
                            >
                              <Sparkles className="h-3.5 w-3.5" />
                              {isBusy ? 'Approving...' : 'Approve Patch'}
                            </button>
                          </>
                        )}
                      </div>
                    </div>

                    <div className="mt-4 grid grid-cols-1 gap-3 md:grid-cols-2">
                      <div className="rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/70 p-3">
                        <div className="text-[11px] font-semibold uppercase text-[#66716F]">
                          Agent Currently Says
                        </div>
                        <p className="mt-1 text-xs leading-relaxed">{conflict.agentSays}</p>
                      </div>
                      <div className="rounded-xl border border-[#E2E5EC] bg-[#F8F9FF] p-3">
                        <div className="text-[11px] font-semibold uppercase text-[#4068F8]">
                          Source Fact
                        </div>
                        <p className="mt-1 text-xs leading-relaxed">{conflict.actualFact}</p>
                      </div>
                    </div>

                    {conflict.verbatimQuote && (
                      <div className="mt-3 rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/50 p-3">
                        <div className="flex items-center gap-1.5 text-[11px] font-semibold uppercase text-[#66716F]">
                          <Quote className="h-3 w-3 text-[#4068F8]" />
                          Verbatim Quote
                        </div>
                        <p className="mt-1 font-mono text-xs">"{conflict.verbatimQuote}"</p>
                      </div>
                    )}

                    <div className="mt-3 rounded-xl border border-[#9AADFE]/50 bg-[#F8F9FF] p-3">
                      <div className="text-[11px] font-semibold uppercase text-[#4068F8]">
                        Proposed Patch
                      </div>
                      <p className="mt-1 font-mono text-xs">{conflict.proposedPatch}</p>
                    </div>
                  </article>
                );
              })
            )}

            {/* Live Agent Prompt State */}
            {board && board.agents.length > 0 && (
              <div className="rounded-2xl border border-[#E2E5EC] bg-white p-5">
                <h2 className="text-sm font-semibold">Agent Prompt State (Post-Patch)</h2>
                <div className="mt-3 space-y-2.5">
                  {board.agents.map((agent) => (
                    <div
                      key={agent.id}
                      className="rounded-xl border border-[#E2E5EC] bg-[#F8F9FF]/60 p-3"
                    >
                      <div className="flex items-center justify-between text-xs font-semibold">
                        <span>{agent.name}</span>
                        <span className="font-mono text-[11px] text-[#66716F]">
                          {agent.topic} • {agent.accessLevel}
                        </span>
                      </div>
                      <p className="mt-1.5 font-mono text-xs text-[#171920]">
                        {agent.currentInstructions}
                      </p>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </section>

          {/* Right Column: SQLite Scenarios + Ingest Form + Audit Log (5 cols) */}
          <aside className="space-y-6 lg:col-span-5">
            {/* Dynamic SQLite Scenario Picker */}
            <div className="rounded-2xl border border-[#E2E5EC] bg-white p-5">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-1.5">
                  <Database className="h-4 w-4 text-[#4068F8]" />
                  <h2 className="text-sm font-semibold">SQLite Scenario Library</h2>
                </div>
                <span className="font-mono text-[11px] text-[#66716F]">
                  {scenarios.length} seeded
                </span>
              </div>

              <div className="mt-3 space-y-2">
                {scenarios.map((sc) => {
                  const isRunningThis = busyId === sc.id;
                  return (
                    <div
                      key={sc.id}
                      className="flex items-center justify-between gap-2 rounded-xl border border-[#E2E5EC] bg-[#F8F9FF]/60 px-3 py-2"
                    >
                      <button
                        type="button"
                        onClick={() => applyScenarioToForm(sc)}
                        title="Load into editor form below"
                        className="min-w-0 flex-1 text-left"
                      >
                        <div className="flex items-center gap-2">
                          <span className="truncate text-xs font-medium text-[#171920]">
                            {sc.name}
                          </span>
                          <span
                            className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-medium ring-1 ${
                              sc.badge === 'Blind Spot'
                                ? 'bg-rose-50 text-rose-700 ring-rose-200'
                                : sc.badge === '0 Tokens'
                                  ? 'bg-emerald-50 text-emerald-700 ring-emerald-200'
                                  : 'bg-white text-[#4068F8] ring-[#E2E5EC]'
                            }`}
                          >
                            {sc.badge}
                          </span>
                        </div>
                        <p className="truncate text-[11px] text-[#66716F]">{sc.title}</p>
                      </button>

                      <button
                        type="button"
                        disabled={busyId !== null}
                        onClick={() => handleRunScenarioDirect(sc)}
                        title="One-click ingest from SQLite"
                        className="inline-flex shrink-0 items-center gap-1 rounded-full bg-[#4068F8] px-2.5 py-1 text-[11px] font-medium text-white hover:bg-[#3156E0] disabled:opacity-50"
                      >
                        {isRunningThis ? (
                          <Loader2 className="h-3 w-3 animate-spin" />
                        ) : (
                          <Play className="h-3 w-3" />
                        )}
                        {isRunningThis ? 'Running...' : 'Run'}
                      </button>
                    </div>
                  );
                })}
              </div>
            </div>

            {/* Custom / Edited Ingestion Form */}
            <form
              onSubmit={handleFormSubmit}
              className="space-y-3 rounded-2xl border border-[#E2E5EC] bg-white p-5"
            >
              <div className="flex items-center justify-between">
                <h2 className="text-sm font-semibold">Custom / Edited Context</h2>
                <FileText className="h-4 w-4 text-[#4068F8]" />
              </div>

              <div>
                <label className="block text-xs font-medium">Title</label>
                <input
                  type="text"
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 px-3 py-2 text-xs"
                  required
                />
              </div>

              <div className="grid grid-cols-3 gap-2">
                <div>
                  <label className="block text-xs font-medium">Source</label>
                  <select
                    value={sourceType}
                    onChange={(e) => setSourceType(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 px-2 py-2 text-xs"
                  >
                    <option value={1}>Policy</option>
                    <option value={0}>Meeting</option>
                    <option value={2}>Slack</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium">Topic</label>
                  <input
                    type="text"
                    value={topic}
                    onChange={(e) => setTopic(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 px-2.5 py-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-medium">Access</label>
                  <select
                    value={accessLevel}
                    onChange={(e) =>
                      setAccessLevel(e.target.value as 'internal' | 'restricted')
                    }
                    className="mt-1 w-full rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 px-2 py-2 text-xs"
                  >
                    <option value="internal">internal</option>
                    <option value="restricted">restricted</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-medium">Policy / Meeting Text</label>
                <textarea
                  rows={4}
                  value={content}
                  onChange={(e) => setContent(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 p-3 text-xs"
                  required
                />
              </div>

              <button
                type="submit"
                disabled={busyId !== null}
                className="w-full rounded-full bg-[#4068F8] py-2 text-xs font-semibold text-white hover:bg-[#3156E0] disabled:opacity-50"
              >
                {busyId === 'form-ingest' ? 'Evaluating...' : 'Ingest Custom / Edited Text'}
              </button>
            </form>

            {board && (
              <div className="rounded-2xl border border-[#E2E5EC] bg-white p-5">
                <h2 className="text-sm font-semibold">Recent Audit Events</h2>
                <div className="mt-3 max-h-72 space-y-2 overflow-y-auto">
                  {board.auditLogs.map((entry) => (
                    <div
                      key={entry.id}
                      className="rounded-xl border border-[#E2E5EC] bg-[#F4F4F5]/60 p-2.5 text-xs"
                    >
                      <div className="flex items-center justify-between font-mono text-[10px] text-[#66716F]">
                        <span className="font-semibold text-[#4068F8]">{entry.action}</span>
                        <span>{new Date(entry.timestampUtc).toLocaleTimeString()}</span>
                      </div>
                      <p className="mt-1">{entry.detail}</p>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </aside>
        </div>
      </main>
    </div>
  );
}