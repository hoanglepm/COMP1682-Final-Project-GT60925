import { TestBed } from '@angular/core/testing';
import { SettingsService } from './settings.service';

describe('SettingsService', () => {
  let service: SettingsService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(SettingsService);
  });

  it('defaults apiBaseUrl to /api', () => {
    expect(service.apiBaseUrl).toBe('/api');
  });

  it('reads apiBaseUrl from localStorage', () => {
    localStorage.setItem('securepr-settings', JSON.stringify({ apiBaseUrl: 'http://custom:9000' }));
    const fresh = new SettingsService();
    expect(fresh.apiBaseUrl).toBe('http://custom:9000');
  });

  it('save persists to localStorage', () => {
    service.save({ apiBaseUrl: 'http://saved:1234' });
    const stored = JSON.parse(localStorage.getItem('securepr-settings') ?? '{}');
    expect(stored.apiBaseUrl).toBe('http://saved:1234');
  });

  it('save merges partial settings', () => {
    service.save({ ingestSecret: 'secret123' });
    expect(service.settings.apiBaseUrl).toBe('/api');
    expect(service.settings.ingestSecret).toBe('secret123');
  });
});
