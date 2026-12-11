import { Injectable } from '@angular/core';

export interface AppSettings {
  apiBaseUrl: string;
  ingestSecret: string;
  githubToken: string;
}

const STORAGE_KEY = 'securepr-settings';

@Injectable({ providedIn: 'root' })
export class SettingsService {
  private _settings: AppSettings = this._load();

  get settings(): AppSettings { return this._settings; }
  get apiBaseUrl(): string { return this._settings.apiBaseUrl; }

  save(settings: Partial<AppSettings>): void {
    this._settings = { ...this._settings, ...settings };
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(this._settings));
    } catch { /* ignore */ }
  }

  private _load(): AppSettings {
    const defaults: AppSettings = {
      apiBaseUrl: (window as any).__ENV__?.API_BASE_URL || '/api',
      ingestSecret: '',
      githubToken: '',
    };
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) return { ...defaults, ...JSON.parse(raw) as Partial<AppSettings> };
    } catch { /* ignore */ }
    return defaults;
  }
}
