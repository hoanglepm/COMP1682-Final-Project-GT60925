import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatMenuModule } from '@angular/material/menu';
import { MatButtonModule } from '@angular/material/button';
import { ApiService } from '@/app/services/api.service';
import { Finding } from '@/app/models/export.model';
import { calculate_score, should_fail_gate, get_severity_config } from '@/app/utils/theme.util';
import { export_as_json, export_as_csv, export_as_markdown, export_as_html } from '@/app/utils/export.util';
import { ScanResult } from '@/app/models/export.model';

interface PRResult {
  repo: string; owner: string; pr_number: number; pr_title: string;
  author: string; opened_at: string; scan_duration: string; findings: Finding[];
}

@Component({
  selector: 'app-result-viewer',
  standalone: true,
  imports: [CommonModule, MatExpansionModule, MatMenuModule, MatButtonModule],
  templateUrl: './result-viewer.component.html',
  styleUrl: './result-viewer.component.scss',
})
export class ResultViewerComponent implements OnInit {
  job_id = '';
  result: PRResult | null = null;
  loading = true;
  error = '';
  active_filter = 'all';
  expanded_set = new Set<number>([0]);

  constructor(private api: ApiService, private route: ActivatedRoute, private router: Router) {}

  ngOnInit(): void {
    this.job_id = this.route.snapshot.paramMap.get('jobId') ?? '';
    if (!this.job_id) return;
    this.api.get<Record<string, unknown>>(`/jobs/${this.job_id}`).subscribe({
      next: (job) => {
        const start = new Date((job['created_at'] as string) ?? Date.now()).getTime();
        const end = job['updated_at'] ? new Date(job['updated_at'] as string).getTime() : Date.now();
        this.result = {
          repo: (job['repo'] as string) ?? 'unknown',
          owner: (job['owner'] as string) ?? 'unknown',
          pr_number: (job['pr_number'] as number) ?? 0,
          pr_title: `PR #${job['pr_number'] ?? 0}`,
          author: 'author',
          opened_at: new Date((job['created_at'] as string) ?? Date.now()).toLocaleDateString(),
          scan_duration: `${Math.max(0.1, (end - start) / 1000).toFixed(1)}s`,
          findings: ((job['result'] as Record<string, unknown>)?.['findings'] as Finding[]) ?? [],
        };
        this.loading = false;
      },
      error: (err: Error) => { this.error = err.message; this.loading = false; },
    });
  }

  get filtered_findings(): Finding[] {
    if (!this.result) return [];
    if (this.active_filter === 'all') return this.result.findings;
    return this.result.findings.filter(f => f.severity.toLowerCase() === this.active_filter);
  }

  get score(): number { return this.result ? calculate_score(this.result.findings) : 0; }
  get should_fail(): boolean { return this.result ? should_fail_gate(this.result.findings) : false; }
  get severity_counts(): Record<string, number> {
    return (this.result?.findings ?? []).reduce((acc, f) => { const s = f.severity.toLowerCase(); acc[s] = (acc[s] ?? 0) + 1; return acc; }, {} as Record<string, number>);
  }

  severity_config(sev: string) { return get_severity_config(sev); }
  set_filter(f: string): void { this.active_filter = f; }
  toggle_expanded(i: number): void { this.expanded_set.has(i) ? this.expanded_set.delete(i) : this.expanded_set.add(i); }
  is_expanded(i: number): boolean { return this.expanded_set.has(i); }

  export_json(): void { if (this.result) export_as_json(this._to_scan_result()); }
  export_csv(): void { if (this.result) export_as_csv(this._to_scan_result()); }
  export_md(): void { if (this.result) export_as_markdown(this._to_scan_result()); }
  export_html(): void { if (this.result) export_as_html(this._to_scan_result()); }

  go_pr_view(): void { this.router.navigate(['/github-pr', this.job_id]); }
  go_back(): void { this.router.navigate(['/queue']); }

  private _to_scan_result(): ScanResult {
    const r = this.result!;
    return { repo: r.repo, owner: r.owner, pr_number: r.pr_number, pr_title: r.pr_title, author: r.author, verdict: this.should_fail ? 'FAIL' : 'PASS', score: this.score, threshold: 15, findings: r.findings };
  }
}
