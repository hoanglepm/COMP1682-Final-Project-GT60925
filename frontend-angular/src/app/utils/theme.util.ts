export const SEVERITY_CONFIG = {
  critical: { color: '#ef4444', bg: 'rgba(239,68,68,0.12)',    border: 'rgba(239,68,68,0.25)',    weight: 10 },
  high:     { color: '#fb923c', bg: 'rgba(249,115,22,0.12)',   border: 'rgba(249,115,22,0.25)',   weight: 5  },
  medium:   { color: '#fbbf24', bg: 'rgba(245,158,11,0.12)',   border: 'rgba(245,158,11,0.25)',   weight: 2  },
  low:      { color: '#34d399', bg: 'rgba(16,185,129,0.12)',   border: 'rgba(16,185,129,0.25)',   weight: 1  },
} as const;

export type SeverityKey = keyof typeof SEVERITY_CONFIG;

export const GATE_THRESHOLD = 15;

export function get_severity_config(severity: string) {
  const key = severity.toLowerCase() as SeverityKey;
  return SEVERITY_CONFIG[key] ?? SEVERITY_CONFIG.low;
}

export function calculate_score(findings: Array<{ severity: string }>): number {
  return findings.reduce((score, f) => score + get_severity_config(f.severity).weight, 0);
}

export function should_fail_gate(findings: Array<{ severity: string }>): boolean {
  const has_critical = findings.some(f => f.severity.toLowerCase() === 'critical');
  return has_critical || calculate_score(findings) >= GATE_THRESHOLD;
}

export function time_since(date_string: string): string {
  const date = new Date(date_string);
  const seconds = Math.floor((Date.now() - date.getTime()) / 1000);
  const intervals: [number, string][] = [[31536000,'y'],[2592000,'mo'],[86400,'d'],[3600,'h'],[60,'m']];
  for (const [secs, label] of intervals) {
    const n = Math.floor(seconds / secs);
    if (n >= 1) return `${n}${label} ago`;
  }
  return `${Math.floor(seconds)}s ago`;
}
