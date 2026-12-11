import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { ApiService } from '@/app/services/api.service';

interface ConnectedRepo { id: string; owner: string; name: string; url: string; host?: string; webhookConfigured: boolean; lastSync: string; status: string; }
interface ConnectResponse extends ConnectedRepo { queued_scans: number; }

@Component({
  selector: 'app-connect-repo',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './connect-repo.component.html',
  styleUrl: './connect-repo.component.scss',
})
export class ConnectRepoComponent implements OnInit {
  repos: ConnectedRepo[] = [];
  loading = true;
  connecting = false;
  error = '';
  notice = '';

  form = this.fb.group({
    repoUrl: ['', Validators.required],
    githubToken: ['', Validators.required],
  });

  constructor(private api: ApiService, private fb: FormBuilder) {}

  ngOnInit(): void {
    this.api.get<ConnectedRepo[]>('/repos').subscribe({
      next: (repos) => { this.repos = repos ?? []; this.loading = false; },
      error: (err: Error) => { this.error = err.message; this.loading = false; },
    });
  }

  connect(): void {
    if (this.form.invalid) return;
    this.connecting = true; this.error = ''; this.notice = '';
    this.api.post<ConnectResponse>('/repos', this.form.value).subscribe({
      next: ({ queued_scans, ...repo }) => {
        this.repos = [repo as ConnectedRepo, ...this.repos];
        this.notice = queued_scans > 0 ? `Connected. Queued ${queued_scans} scan(s) for open PRs.` : 'Connected. New PRs will be scanned automatically.';
        this.form.reset(); this.connecting = false;
      },
      error: (err: Error) => { this.error = err.message; this.connecting = false; },
    });
  }

  disconnect(id: string): void {
    if (!confirm('Disconnect this repository? Its webhook, token, and all scans will be deleted.')) return;
    this.api.delete<{ ok: boolean }>(`/repos/${id}`).subscribe({
      next: () => { this.repos = this.repos.filter(r => r.id !== id); },
      error: (err: Error) => { this.error = err.message; },
    });
  }

  configure_webhook(id: string): void {
    this.api.post<ConnectedRepo>(`/repos/${id}/webhook`, {}).subscribe({
      next: (repo) => { this.repos = this.repos.map(r => r.id === id ? repo : r); },
      error: (err: Error) => { this.error = err.message; },
    });
  }
}
