import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { interval, Subscription } from 'rxjs';
import { switchMap, startWith } from 'rxjs/operators';
import { ApiService } from '@/app/services/api.service';
import { Job } from '@/app/models/job.model';
import { time_since } from '@/app/utils/theme.util';

interface ScanRow { id: string; repo: string; pr_number: number; status: string; count: number; severity: string; duration: string; time_ago: string; }
interface Activity { id: string; type: string; message: string; time_ago: string; }
interface Stats { prs_scanned: number; issues_detected: number; pass_rate: number; }

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit, OnDestroy {
  stats: Stats = { prs_scanned: 0, issues_detected: 0, pass_rate: 100 };
  recent_scans: ScanRow[] = [];
  activities: Activity[] = [];
  loading = true;
  error = '';
  today = new Date().toLocaleDateString('en-US', { month: 'long', day: 'numeric', year: 'numeric' });
  private sub?: Subscription;

  constructor(private api: ApiService, private router: Router) {}

  ngOnInit(): void {
    this.sub = interval(5000).pipe(
      startWith(0),
      switchMap(() => this.api.get<Job[]>('/jobs')),
    ).subscribe({
      next: (jobs) => {
        const list = jobs ?? [];
        let issues = 0; let pass_count = 0;
        this.recent_scans = list.slice(0, 10).map(job => {
          const status = job.status === 'done' ? (job.result?.should_fail ? 'fail' : 'pass') : job.status === 'failed' ? 'fail' : job.status;
          if (job.result?.count) issues += job.result.count;
          if (status === 'pass') pass_count++;
          const start = new Date(job.created_at ?? Date.now()).getTime();
          const end = job.updated_at ? new Date(job.updated_at).getTime() : Date.now();
          return { id: job.id, repo: job.repo ?? 'unknown', pr_number: job.pr_number ?? 0, status, count: job.result?.count ?? 0, severity: status === 'fail' ? 'critical' : '', duration: `${Math.max(0.1, (end - start) / 1000).toFixed(1)}s`, time_ago: time_since(job.created_at ?? new Date().toISOString()) };
        });
        this.stats = { prs_scanned: list.length, issues_detected: issues, pass_rate: list.length > 0 ? Math.round((pass_count / list.length) * 100) : 100 };
        this.activities = this.recent_scans.slice(0, 5).map((s, i) => ({
          id: `${s.id}-${i}`, type: s.status === 'pass' ? 'pass' : s.status === 'fail' ? 'critical' : 'queued',
          message: s.status === 'pass' ? `${s.repo} #${s.pr_number} passed all checks` : s.status === 'fail' ? `Issues found in ${s.repo} #${s.pr_number} (${s.count} findings)` : `Scan queued for ${s.repo} #${s.pr_number}`,
          time_ago: s.time_ago,
        }));
        this.loading = false; this.error = '';
      },
      error: (err: Error) => { this.error = err.message; this.loading = false; },
    });
  }

  ngOnDestroy(): void { this.sub?.unsubscribe(); }
  open_scan(id: string): void { this.router.navigate(['/results', id]); }
  go_connect(): void { this.router.navigate(['/connect']); }
  go_queue(): void { this.router.navigate(['/queue']); }
}
