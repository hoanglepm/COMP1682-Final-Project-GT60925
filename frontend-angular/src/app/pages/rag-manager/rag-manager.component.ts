import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatTabsModule } from '@angular/material/tabs';
import { MatButtonModule } from '@angular/material/button';
import { HttpClient } from '@angular/common/http';
import { SettingsService } from '@/app/services/settings.service';
import { ApiService } from '@/app/services/api.service';

interface KBStats { total_chunks: number; total_sources: number; db_size_bytes: number; }
interface Source { source: string; chunk_count: number; created_at: string; }
interface AskSource { source: string; score: number; text: string; }
interface AskResult { answer: string; sources: AskSource[]; llm_used: boolean; }

@Component({
  selector: 'app-rag-manager',
  standalone: true,
  imports: [CommonModule, FormsModule, MatTabsModule, MatButtonModule],
  templateUrl: './rag-manager.component.html',
  styleUrl: './rag-manager.component.scss',
})
export class RagManagerComponent implements OnInit {
  stats: KBStats | null = null;
  drag_active = false;
  uploading = false;
  upload_result = '';
  upload_error = '';
  question = '';
  asking = false;
  ask_result: AskResult | null = null;
  ask_error = '';
  sources: Source[] = [];
  loading_sources = false;
  sources_error = '';

  constructor(private http: HttpClient, private settings: SettingsService, private api: ApiService) {}

  ngOnInit(): void { this.fetch_stats(); }

  get base(): string { return this.settings.apiBaseUrl; }

  fetch_stats(): void {
    this.api.get<KBStats>('/rag/stats').subscribe({ next: (s) => { this.stats = s; }, error: () => {} });
  }

  on_drag(active: boolean): void { this.drag_active = active; }

  on_drop(e: DragEvent): void {
    e.preventDefault(); this.drag_active = false;
    if (e.dataTransfer?.files.length) this.upload_files(e.dataTransfer.files);
  }

  on_file_input(e: Event): void {
    const files = (e.target as HTMLInputElement).files;
    if (files?.length) this.upload_files(files);
  }

  upload_files(files: FileList): void {
    this.uploading = true; this.upload_result = ''; this.upload_error = '';
    const fd = new FormData();
    Array.from(files).forEach(f => fd.append('files', f));
    this.http.post<{ ingested: number }>(`${this.base}/rag/ingest/files`, fd).subscribe({
      next: (r) => { this.upload_result = `Ingested ${r.ingested} chunk(s) successfully.`; this.fetch_stats(); this.uploading = false; },
      error: (err) => { this.upload_error = err.message ?? 'Upload failed'; this.uploading = false; },
    });
  }

  ask(): void {
    if (!this.question.trim()) return;
    this.asking = true; this.ask_error = ''; this.ask_result = null;
    this.api.post<AskResult>('/rag/ask', { question: this.question }).subscribe({
      next: (r) => { this.ask_result = r; this.asking = false; },
      error: (err: Error) => { this.ask_error = err.message; this.asking = false; },
    });
  }

  load_sources(): void {
    this.loading_sources = true;
    this.api.get<Source[]>('/rag/sources').subscribe({
      next: (s) => { this.sources = s ?? []; this.loading_sources = false; },
      error: (err: Error) => { this.sources_error = err.message; this.loading_sources = false; },
    });
  }

  delete_source(source: string): void {
    if (!confirm(`Delete source "${source}"?`)) return;
    this.api.delete<{ ok: boolean }>(`/rag/sources/${encodeURIComponent(source)}`).subscribe({
      next: () => { this.sources = this.sources.filter(s => s.source !== source); this.fetch_stats(); },
      error: (err: Error) => { this.sources_error = err.message; },
    });
  }
}
