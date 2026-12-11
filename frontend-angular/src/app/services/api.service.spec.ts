import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ApiService } from './api.service';
import { SettingsService } from './settings.service';

describe('ApiService', () => {
  let service: ApiService;
  let http_mock: HttpTestingController;
  let settings_spy: jasmine.SpyObj<SettingsService>;

  beforeEach(() => {
    settings_spy = jasmine.createSpyObj('SettingsService', [], { apiBaseUrl: 'http://localhost:8000' });
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [ApiService, { provide: SettingsService, useValue: settings_spy }],
    });
    service = TestBed.inject(ApiService);
    http_mock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => { http_mock.verify(); });

  it('GET resolves with response body', (done) => {
    service.get<{ id: string }>('/jobs').subscribe({ next: (r) => { expect(r.id).toBe('abc'); done(); } });
    http_mock.expectOne('http://localhost:8000/jobs').flush({ id: 'abc' });
  });

  it('GET throws on non-2xx', (done) => {
    service.get('/jobs').subscribe({ error: (err) => { expect(err.message).toBeTruthy(); done(); } });
    http_mock.expectOne('http://localhost:8000/jobs').flush('Not Found', { status: 404, statusText: 'Not Found' });
  });

  it('POST sends body and resolves', (done) => {
    service.post<{ ok: boolean }>('/repos', { repoUrl: 'x' }).subscribe({ next: (r) => { expect(r.ok).toBeTrue(); done(); } });
    const req = http_mock.expectOne('http://localhost:8000/repos');
    expect(req.request.method).toBe('POST');
    req.flush({ ok: true });
  });

  it('DELETE sends DELETE method', (done) => {
    service.delete<{ ok: boolean }>('/repos/1').subscribe({ next: (r) => { expect(r.ok).toBeTrue(); done(); } });
    const req = http_mock.expectOne('http://localhost:8000/repos/1');
    expect(req.request.method).toBe('DELETE');
    req.flush({ ok: true });
  });
});
