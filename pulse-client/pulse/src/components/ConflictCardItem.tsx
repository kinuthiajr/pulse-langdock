import { Check, EyeOff, Quote, ShieldAlert, Sparkles, X } from 'lucide-react';
import type { ConflictCard } from '../types/pulse';

interface ConflictCardItemProps {
  conflict: ConflictCard;
  busyId: string | null;
  onApprove: (id: string) => void;
  onDismiss: (id: string) => void;
}

export function ConflictCardItem({
  conflict,
  busyId,
  onApprove,
  onDismiss,
}: ConflictCardItemProps) {
  const isPending = conflict.status?.toLowerCase() === 'Pending';
  const isCritical = conflict.severity === 'Critical';
  const isBusy = busyId === conflict.id;

  return (
    <article
      className={`rounded-2xl border p-5 transition ${
        isPending
          ? isCritical
            ? 'border-rose-200 bg-white shadow-xs'
            : 'border-ld-periwinkle/60 bg-white shadow-xs'
          : 'border-ld-border bg-white/70 opacity-80'
      }`}
    >
      {/* Header Row */}
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <span
              className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-medium ${
                isCritical
                  ? 'bg-rose-50 text-rose-700 ring-1 ring-rose-200'
                  : 'bg-amber-50 text-amber-800 ring-1 ring-amber-200'
              }`}
            >
              {isCritical ? <EyeOff className="h-3 w-3" /> : <ShieldAlert className="h-3 w-3" />}
              {isCritical ? 'Critical • Permission Blind Spot' : `${conflict.severity} • Instruction Drift`}
            </span>

            <span
              className={`rounded-full px-2.5 py-0.5 text-xs font-medium ${
                conflict.status === 'Approved'
                  ? 'bg-emerald-50 text-emerald-700 ring-1 ring-emerald-200'
                  : conflict.status === 'Dismissed'
                  ? 'bg-slate-100 text-slate-600'
                  : 'bg-ld-card-tint text-ld-blue ring-1 ring-ld-periwinkle/50'
              }`}
            >
              {conflict.status}
            </span>
          </div>

          <h3 className="mt-2 text-base font-semibold text-ld-ink">{conflict.agentName}</h3>
          <p className="text-xs text-ld-muted">
            Triggered by <span className="font-medium text-ld-ink">{conflict.sourceTitle}</span> •{' '}
            <span className="font-mono">{conflict.tokensUsed} tokens used</span>
          </p>
        </div>

        {isPending && (
          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={isBusy}
              onClick={() => onDismiss(conflict.id)}
              className="inline-flex items-center gap-1 rounded-full border border-ld-border bg-white px-3.5 py-1.5 text-xs font-medium text-ld-muted transition hover:bg-ld-surface hover:text-ld-ink disabled:opacity-50"
            >
              <X className="h-3.5 w-3.5" />
              Dismiss
            </button>
            <button
              type="button"
              disabled={isBusy}
              onClick={() => onApprove(conflict.id)}
              className="inline-flex items-center gap-1.5 rounded-full bg-ld-blue px-4 py-1.5 text-xs font-medium text-white shadow-xs transition hover:bg-ld-blue-hover disabled:opacity-50"
            >
              <Check className="h-3.5 w-3.5" />
              {isBusy ? 'Applying...' : 'Approve Patch'}
            </button>
          </div>
        )}
      </div>

      {/* Side-by-Side Drift Comparison */}
      <div className="mt-4 grid grid-cols-1 gap-3 md:grid-cols-2">
        <div className="rounded-xl border border-rose-100 bg-rose-50/40 p-3.5">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-rose-700">
            Current Agent Instruction
          </div>
          <p className="mt-1.5 text-sm leading-relaxed text-ld-ink">{conflict.agentSays}</p>
        </div>

        <div className="rounded-xl border border-emerald-100 bg-emerald-50/40 p-3.5">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-emerald-700">
            Verified Source Fact
          </div>
          <p className="mt-1.5 text-sm leading-relaxed text-ld-ink">{conflict.actualFact}</p>
        </div>
      </div>

      {/* Verbatim Quote Receipt */}
      {conflict.verbatimQuote && (
        <div className="mt-3 rounded-xl border border-ld-border bg-ld-surface/80 p-3.5">
          <div className="flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-ld-muted">
            <Quote className="h-3.5 w-3.5 text-ld-blue" />
            Verbatim Quote Receipt
          </div>
          <blockquote className="mt-1 border-l-2 border-ld-blue pl-3 font-mono text-xs leading-relaxed text-ld-ink">
            "{conflict.verbatimQuote}"
          </blockquote>
        </div>
      )}

      {/* Proposed Machine Patch */}
      <div className="mt-3 rounded-xl border border-ld-periwinkle/50 bg-ld-card-tint p-3.5">
        <div className="flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wider text-ld-blue">
          <Sparkles className="h-3.5 w-3.5" />
          Proposed Agent Instruction Patch
        </div>
        <p className="mt-1.5 font-mono text-xs leading-relaxed text-ld-ink">
          {conflict.proposedPatch}
        </p>
      </div>
    </article>
  );
}