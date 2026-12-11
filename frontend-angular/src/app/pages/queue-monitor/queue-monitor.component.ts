import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { interval, Subscription } from 'rxjs';
import { switchMap, startWith } from 'rxjs/operators';
import { ApiService } from '@/app/services/api.service';
import { Job } from '@/app/models/job.model';

@Component({
  selector: 'app-queue-monitor',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './queue-monitor.component.html',
  styleUrl: './queue-monitor.component.scss',
})
export class QueueMonitorComponent implements OnInit, OnDestroy {
  jobs: Job[] = [];
  loading = false;
  error = '';
  private sub?: Subscription;

  constructor(private api: ApiService, private router: Router) {}

  ngOnInit(): void { this.start_poll(); }

  ngOnDestroy(): void { this.sub?.unsubscribe(); }

  start_poll(): void {
    this.sub?.unsubscribe();
    this.loading = true;
    this.sub = interval(60000).pipe(
      startWith(0),
      switchMap(() => this.api.get<Job[]>('/jobs')),
    ).subscribe({
      next: (jobs) => { this.jobs = jobs ?? []; this.loading = false; this.error = ''; },
      error: (err: Error) => { this.error = err.message; this.loading = false; },
    });
  }

  refresh(): void { this.start_poll(); }
  clear(): void { this.jobs = []; this.error = ''; }
  open_job(id: string): void { this.router.navigate(['/results', id]); }

  status_class(status: string): string {
    if (status === 'done') return 'pass';
    if (status === 'failed') return 'fail';
    if (status === 'running') return 'running';
    return 'queued';
  }
}
