import { useState } from 'react';
import { Send, Sparkles } from 'lucide-react';
import type { IngestRequest, IngestResult } from '../types/pulse';

interface IngestPanelProps {
  isSubmitting: boolean;
  lastResult: IngestResult | null;
  onSubmit: (req: IngestRequest) => Promise<void>;
}

const PRESETS: { label: string; badge: string; payload: IngestRequest }[] = [
  {
    label: 'DE Travel Policy Drift',
    badge: 'High Drift',
    payload: {
      title: 'Q4 Reisekostenrichtlinie (Travel Policy Update)',
      sourceType: 1,
      topic: 'general',
      accessLevel: 'internal',
      content:
        'Aktualisierung Q4: Ab sofort wird das Hotel-Limit auf EUR 120 pro Nacht in europäischen Städten herabgesetzt.',
    },
  },
  {
    label: 'Restricted SLA Meeting',
    badge: 'Blind Spot',
    payload: {
      title: 'Legal & Product Sync — Enterprise SLA',
      sourceType: 0,
      topic: 'sla',
      accessLevel: 'restricted',
      content:
        'Decision: Standard Enterprise SLA is revised to 99.9% monthly uptime and a 4-hour P1 response.',
    },
  },
  {
    label: 'Unrelated DevOps Note',
    badge: '0 Tokens',
    payload: {
      title: 'CI Runner Ubuntu Upgrade',
      sourceType: 0,
      topic: 'devops',
      accessLevel: 'internal',
      content: 'Upgraded GitHub Actions runners from Ubuntu 22.04 to Ubuntu 24.04.',
    },
  },
];

export function IngestPanel({ isSubmitting, lastResult, onSubmit }: IngestPanelProps) {
  const [title, setTitle] = useState(PRESETS[0].payload.title);
  const [sourceType, setSourceType] = useState<number>(PRESETS[0].payload.sourceType);
  const [topic, setTopic] = useState(PRESETS[0].payload.topic);
  const [accessLevel, setAccessLevel] = useState<'internal' | 'restricted'>(
    PRESETS[0].payload.accessLevel
  );
  const [content, setContent] = useState(PRESETS[0].payload.content);

  const applyPreset = (preset: IngestRequest) => {
    setTitle(preset.title);
    setSourceType(preset.sourceType);
    setTopic(preset.topic);
    setAccessLevel(preset.accessLevel);
    setContent(preset.content);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim() || !content.trim()) return;
    await onSubmit({ title, sourceType, topic, accessLevel, content });
  };

  return (
    <div className="rounded-2xl border border-ld-border bg-white p-5 shadow-xs">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-sm font-semibold text-ld-ink">Ingest Context Update</h2>
          <p className="text-xs text-ld-muted">
            Simulate a policy doc, knowledge file, or meeting transcript
          </p>
        </div>
        <Sparkles className="h-4 w-4 text-ld-blue" />
      </div>

      {/* Quick Demo Scenario Pills */}
      <div className="mt-3.5 flex flex-wrap gap-1.5">
        {PRESETS.map((p) => (
          <button
            key={p.label}
            type="button"
            onClick={() => applyPreset(p.payload)}
            className="inline-flex items-center gap-1.5 rounded-full border border-ld-border bg-ld-card-tint px-3 py-1 text-xs font-medium text-ld-ink transition hover:border-ld-blue/50 hover:text-ld-blue"
          >
            <span>{p.label}</span>
            <span className="rounded-full bg-white px-1.5 py-0.2 text-[10px] text-ld-blue">
              {p.badge}
            </span>
          </button>
        ))}
      </div>

      <form onSubmit={handleSubmit} className="mt-4 space-y-3">
        <div>
          <label className="block text-xs font-medium text-ld-ink">Document / Meeting Title</label>
          <input
            type="text"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            className="mt-1 w-full rounded-xl border border-ld-border bg-ld-surface/50 px-3 py-2 text-xs text-ld-ink outline-none transition focus:border-ld-blue focus:bg-white"
            required
          />
        </div>

        <div className="grid grid-cols-2 gap-2.5">
          <div>
            <label className="block text-xs font-medium text-ld-ink">Source Type</label>
            <select
              value={sourceType}
              onChange={(e) => setSourceType(Number(e.target.value))}
              className="mt-1 w-full rounded-xl border border-ld-border bg-ld-surface/50 px-2.5 py-2 text-xs text-ld-ink outline-none focus:border-ld-blue focus:bg-white"
            >
              <option value={1}>Policy / Knowledge Doc</option>
              <option value={0}>Meeting Transcript</option>
              <option value={2}>Slack Decision</option>
            </select>
          </div>

          <div>
            <label className="block text-xs font-medium text-ld-ink">Access Boundary</label>
            <select
              value={accessLevel}
              onChange={(e) => setAccessLevel(e.target.value as 'internal' | 'restricted')}
              className="mt-1 w-full rounded-xl border border-ld-border bg-ld-surface/50 px-2.5 py-2 text-xs text-ld-ink outline-none focus:border-ld-blue focus:bg-white"
            >
              <option value="internal">internal (Shared)</option>
              <option value="restricted">restricted (Confidential)</option>
            </select>
          </div>
        </div>

        <div>
          <label className="block text-xs font-medium text-ld-ink">Content / Excerpt</label>
          <textarea
            rows={4}
            value={content}
            onChange={(e) => setContent(e.target.value)}
            className="mt-1 w-full rounded-xl border border-ld-border bg-ld-surface/50 p-3 text-xs leading-relaxed text-ld-ink outline-none transition focus:border-ld-blue focus:bg-white"
            required
          />
        </div>

        <button
          type="submit"
          disabled={isSubmitting}
          className="inline-flex w-full items-center justify-center gap-2 rounded-full bg-ld-blue px-4 py-2 text-xs font-medium text-white shadow-xs transition hover:bg-ld-blue-hover disabled:opacity-50"
        >
          <Send className="h-3.5 w-3.5" />
          {isSubmitting ? 'Running System 1 + 2 Triage...' : 'Run Drift Analysis'}
        </button>
      </form>

      {lastResult && (
        <div
          className={`mt-3 rounded-xl border px-3.5 py-2.5 text-xs ${
            lastResult.isDuplicate
              ? 'border-ld-periwinkle/60 bg-ld-card-tint text-ld-blue'
              : lastResult.conflictsFound > 0
              ? 'border-amber-200 bg-amber-50 text-amber-900'
              : 'border-emerald-200 bg-emerald-50 text-emerald-900'
          }`}
        >
          {lastResult.isDuplicate
            ? 'System 1 Deduplicated: Identical SHA-256 hash blocked at 0 LLM tokens.'
            : lastResult.conflictsFound > 0
            ? `Detected ${lastResult.conflictsFound} contradiction(s) requiring governance approval.`
            : 'Checked via System 1/2: No instruction contradictions detected.'}
        </div>
      )}
    </div>
  );
}