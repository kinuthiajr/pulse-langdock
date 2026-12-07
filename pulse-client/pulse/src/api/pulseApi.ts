import type {
  BoardResponse,
  ConflictCard,
  HealthResponse,
  IngestRequest,
  IngestResult,
  ScenarioTemplate,
  WorkspaceSyncResult,
} from '../types/pulse';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5176';

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    headers: {
      'Content-Type': 'application/json',
      ...(init?.headers ?? {}),
    },
    ...init,
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || `Request failed with status ${response.status}`);
  }

  return response.json() as Promise<T>;
}

export const pulseApi = {
  getHealth: () => request<HealthResponse>('/api/health'),
  getBoard: () => request<BoardResponse>('/api/board'),
  getScenarios: () => request<ScenarioTemplate[]>('/api/scenarios'),
  ingest: (payload: IngestRequest) =>
    request<IngestResult>('/api/ingest', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  syncLangdock: (knowledgeFolderId?: string) =>
    request<WorkspaceSyncResult>('/api/sync/langdock', {
      method: 'POST',
      body: JSON.stringify({ knowledgeFolderId: knowledgeFolderId || null }),
    }),
  approveConflict: (id: string) =>
    request<ConflictCard>(`/api/conflicts/${id}/approve`, {
      method: 'POST',
    }),
  dismissConflict: (id: string, reason?: string) =>
    request<ConflictCard>(`/api/conflicts/${id}/dismiss`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),
  resetDemo: () =>
    request<{ status: string }>('/api/reset', {
      method: 'POST',
    }),
};