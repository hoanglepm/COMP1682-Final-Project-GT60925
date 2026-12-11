import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '@/app/services/api.service';

interface DiffLine { type: 'context' | 'add' | 'del'; old_num?: number; new_num?: number; content: string; has_comment?: boolean; comment_text?: string; comment_severity?: string; }
interface DiffFile { filename: string; additions: number; deletions: number; lines: DiffLine[]; }

@Component({
  selector: 'app-github-pr-view',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './github-pr-view.component.html',
  styleUrl: './github-pr-view.component.scss',
})
export class GitHubPrViewComponent implements OnInit {
  job_id = '';
  diff_files: DiffFile[] = [];
  pr_data: Record<string, unknown> | null = null;
  loading = true;
  error = '';

  constructor(private api: ApiService, private route: ActivatedRoute, private router: Router) {}

  ngOnInit(): void {
    this.job_id = this.route.snapshot.paramMap.get('jobId') ?? '';
    if (!this.job_id) return;
    this.api.get<Record<string, unknown>>(`/jobs/${this.job_id}`).subscribe({
      next: (job) => {
        this.pr_data = job;
        const findings: Record<string, unknown>[] = ((job['result'] as Record<string, unknown>)?.['findings'] as Record<string, unknown>[]) ?? [];
        this.diff_files = findings.map(f => {
          const lines: DiffLine[] = [];
          if (f['vulnerable_code']) {
            (f['vulnerable_code'] as string).split('\n').forEach((l, i) => lines.push({ type: 'del', old_num: ((f['line_start'] as number) ?? 1) + i, content: l, has_comment: i === 0, comment_text: (f['risk'] as string) || (f['description'] as string), comment_severity: f['severity'] as string }));
          }
          if (f['safe_fix']) {
            (f['safe_fix'] as string).split('\n').forEach((l, i) => lines.push({ type: 'add', new_num: ((f['line_start'] as number) ?? 1) + i, content: l }));
          }
          return { filename: (f['file_path'] as string) ?? 'unknown', additions: f['safe_fix'] ? (f['safe_fix'] as string).split('\n').length : 0, deletions: f['vulnerable_code'] ? (f['vulnerable_code'] as string).split('\n').length : 0, lines };
        });
        this.loading = false;
      },
      error: (err: Error) => { this.error = err.message; this.loading = false; },
    });
  }

  go_results(): void { this.router.navigate(['/results', this.job_id]); }
  go_back(): void { this.router.navigate(['/queue']); }
  total_additions(): number { return this.diff_files.reduce((a, f) => a + f.additions, 0); }
  total_deletions(): number { return this.diff_files.reduce((a, f) => a + f.deletions, 0); }
}
