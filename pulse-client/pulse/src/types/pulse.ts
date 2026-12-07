export interface HealthResponse {
  status: string;
  mode: string;
  persistence: string;
  model: string;
}

export interface AgentRecord {
  id: string;
  name: string;
  topic: string;
  accessLevel: string;
  currentInstructions: string;
}

export interface ContextItem {
  id: string;
  title: string;
  sourceType: number;
  topic: string;
  accessLevel: string;
  content: string;
  contentHash: string;
  createdAtUtc: string;
}

export interface ConflictCard {
  id: string;
  agentId: string;
  agentName: string;
  sourceTitle: string;
  severity: 'Critical' | 'High' | 'Medium' | string;
  agentSays: string;
  actualFact: string;
  verbatimQuote: string;
  proposedPatch: string;
  status: 'Pending' | 'Approved' | 'Dismissed' | string;
  tokensUsed: number;
  naiveTokensSaved: number;
  createdAtUtc: string;
}

export interface AuditLogEntry {
  id: string;
  timestampUtc: string;
  action: string;
  detail: string;
}

export interface TokenStats {
  tokensUsed: number;
  naiveTokensBaseline: number;
  tokensSaved: number;
  savingsPercent: number;
}

export interface BoardResponse {
  agents: AgentRecord[];
  contextHistory: ContextItem[];
  conflicts: ConflictCard[];
  auditLogs: AuditLogEntry[];
  tokenStats: TokenStats;
}

export interface IngestRequest {
  title: string;
  sourceType: number; // 0 = MeetingTranscript, 1 = PolicyDocument, 2 = SlackDecision
  topic: string;
  accessLevel: 'internal' | 'restricted';
  content: string;
}

export interface IngestResult {
  item: ContextItem;
  isDuplicate: boolean;
  conflictsFound: number;
}

export interface WorkspaceSyncResult {
  agentsSynced: number;
  knowledgeFilesIngested: number;
  duplicatesSkipped: number;
  conflictsFound: number;
}

export interface ScenarioTemplate {
  id: string;
  name: string;
  badge: string;
  title: string;
  sourceType: number; // 0 = MeetingTranscript, 1 = PolicyDocument, 2 = SlackDecision
  topic: string;
  accessLevel: 'internal' | 'restricted' | string;
  content: string;
}