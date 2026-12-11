export interface Finding {
  severity: string;
  title: string;
  file_path: string;
  line_start?: number;
  line_end?: number;
  description: string;
  risk: string;
  recommendation: string;
  vulnerable_code?: string;
  safe_fix?: string;
  owasp_category?: string;
  confidence?: number;
  policy_sources?: PolicySource[];
}

export interface PolicySource {
  source: string;
  chunk_index: number;
  total_chunks: number;
  score: number;
  excerpt: string;
}

export interface ScanResult {
  scan_id?: string;
  repo: string;
  owner: string;
  pr_number: number;
  pr_title: string;
  author: string;
  scanned_at?: string;
  verdict: 'PASS' | 'FAIL';
  score: number;
  threshold: number;
  findings: Finding[];
}
