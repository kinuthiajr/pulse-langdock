import { AlertTriangle, Bot, Cpu, FileCheck2 } from 'lucide-react';
import type { BoardResponse } from '../types/pulse';

interface MetricsRowProps {
  board: BoardResponse;
}

export function MetricsRow({ board }: MetricsRowProps) {
  const pendingCount = board.conflicts.filter((c) => c.status === 'Pending').length;
  const criticalCount = board.conflicts.filter(
    (c) => c.status === 'Pending' && c.severity === 'Critical'
  ).length;
  const { tokensSaved, savingsPercent, tokensUsed, naiveTokensBaseline } = board.tokenStats;

  return (
    <section className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-4">
      {/* Hero Periwinkle Gradient Card: System 1 Token Savings */}
      <div className="relative overflow-hidden rounded-2xl border border-ld-periwinkle/50 bg-gradient-to-br from-[#EEF2FF] via-[#F8F9FF] to-white p-5 shadow-xs">
        <div className="flex items-center justify-between">
          <span className="text-xs font-medium text-ld-blue">System 1 Token Efficiency</span>
          <Cpu className="h-4 w-4 text-ld-blue" />
        </div>
        <div className="mt-3 flex items-baseline gap-2">
          <span className="text-3xl font-semibold tracking-tight text-ld-ink">
            {savingsPercent}%
          </span>
          <span className="text-xs font-medium text-emerald-700">saved</span>
        </div>
        <p className="mt-1.5 font-mono text-[11px] text-ld-muted">
          {tokensSaved.toLocaleString()} tokens avoided ({tokensUsed}/{naiveTokensBaseline} used)
        </p>
      </div>

      {/* Pending Drift Alerts */}
      <div className="rounded-2xl border border-ld-border bg-white p-5 shadow-xs">
        <div className="flex items-center justify-between">
          <span className="text-xs font-medium text-ld-muted">Pending Governance Patches</span>
          <AlertTriangle className="h-4 w-4 text-amber-500" />
        </div>
        <div className="mt-3 flex items-baseline gap-2">
          <span className="text-3xl font-semibold tracking-tight text-ld-ink">{pendingCount}</span>
          {criticalCount > 0 && (
            <span className="rounded-full bg-rose-50 px-2 py-0.5 text-[11px] font-medium text-rose-700 ring-1 ring-rose-200">
              {criticalCount} blind spot
            </span>
          )}
        </div>
        <p className="mt-1.5 text-xs text-ld-muted">
          Awaiting human review with verbatim quote receipts
        </p>
      </div>

      {/* Monitored Agents */}
      <div className="rounded-2xl border border-ld-border bg-white p-5 shadow-xs">
        <div className="flex items-center justify-between">
          <span className="text-xs font-medium text-ld-muted">Monitored Workspace Agents</span>
          <Bot className="h-4 w-4 text-ld-blue" />
        </div>
        <div className="mt-3 flex items-baseline gap-2">
          <span className="text-3xl font-semibold tracking-tight text-ld-ink">
            {board.agents.length}
          </span>
          <span className="text-xs text-ld-muted">indexed</span>
        </div>
        <p className="mt-1.5 text-xs text-ld-muted">
          {board.contextHistory.length} context items hashed in SQLite
        </p>
      </div>

      {/* Dark Ink Enterprise Audit Card */}
      <div className="rounded-2xl bg-ld-ink p-5 text-white shadow-xs">
        <div className="flex items-center justify-between">
          <span className="text-xs font-medium text-ld-periwinkle">Immutable Audit Trail</span>
          <FileCheck2 className="h-4 w-4 text-ld-periwinkle" />
        </div>
        <div className="mt-3 flex items-baseline gap-2">
          <span className="text-3xl font-semibold tracking-tight">
            {board.auditLogs.length}
          </span>
          <span className="text-xs text-slate-400">events</span>
        </div>
        <p className="mt-1.5 text-xs text-slate-300">
          SHA-256 deduplication + EU-hosted System 2 logs
        </p>
      </div>
    </section>
  );
}