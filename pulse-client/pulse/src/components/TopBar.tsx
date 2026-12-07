import { RefreshCw, RotateCcw, ShieldCheck, Sparkles } from 'lucide-react';
import type { HealthResponse } from '../types/pulse';

interface TopBarProps {
  health: HealthResponse | null;
  isSyncing: boolean;
  isResetting: boolean;
  onSync: () => void;
  onReset: () => void;
}

export function TopBar({ health, isSyncing, isResetting, onSync, onReset }: TopBarProps) {
  return (
    <header className="sticky top-0 z-30 border-b border-ld-border bg-white/85 backdrop-blur-md">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-6 py-3.5">
        <div className="flex items-center gap-3">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-ld-blue text-white shadow-xs">
            <ShieldCheck className="h-5 w-5" />
          </div>
          <div>
            <div className="flex items-center gap-2">
              <span className="text-base font-semibold tracking-tight text-ld-ink">Pulse</span>
              <span className="rounded-full bg-ld-card-tint px-2.5 py-0.5 text-xs font-medium text-ld-blue ring-1 ring-ld-periwinkle/50">
                Living Truth Board
              </span>
            </div>
            
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          {health && (
            <div className="hidden items-center gap-2 rounded-full border border-ld-border bg-ld-surface px-3 py-1 text-xs text-ld-ink sm:flex">
              <span className="h-2 w-2 rounded-full bg-emerald-500" />
              <span className="font-medium uppercase">{health.mode}</span>
              <span className="text-ld-muted">•</span>
              <span className="font-mono text-[11px] text-ld-muted">{health.persistence}</span>
              <span className="text-ld-muted">•</span>
              <span className="font-mono text-[11px] text-ld-muted">{health.model}</span>
            </div>
          )}

          <button
            type="button"
            onClick={onSync}
            disabled={isSyncing}
            className="inline-flex items-center gap-1.5 rounded-full bg-ld-blue px-4 py-1.5 text-xs font-medium text-white shadow-xs transition hover:bg-ld-blue-hover disabled:opacity-50"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${isSyncing ? 'animate-spin' : ''}`} />
            {isSyncing ? 'Syncing Workspace...' : 'Sync Langdock'}
          </button>

          <button
            type="button"
            onClick={onReset}
            disabled={isResetting}
            className="inline-flex items-center gap-1.5 rounded-full border border-ld-border bg-white px-3.5 py-1.5 text-xs font-medium text-ld-ink transition hover:bg-ld-surface disabled:opacity-50"
          >
            <RotateCcw className={`h-3.5 w-3.5 ${isResetting ? 'animate-spin' : ''}`} />
            Reset Demo
          </button>
        </div>
      </div>
    </header>
  );
}