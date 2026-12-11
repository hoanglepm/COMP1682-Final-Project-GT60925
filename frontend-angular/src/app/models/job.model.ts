export type JobStatus = 'queued' | 'running' | 'done' | 'failed' | 'skipped';

export type PrState = 'open' | 'closed';

export type JobResult = {
  overall: string;
  should_fail: boolean;
  count: number;
  findings?: unknown[];
};

export type Job = {
  id: string;
  status: JobStatus;
  owner?: string;
  repo?: string;
  host?: string;
  pr_number?: number;
  head_sha?: string;
  pr_state?: PrState;
  result?: JobResult;
  error?: string;
  created_at?: string;
  updated_at?: string;
};
