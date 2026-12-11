import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ConnectRepoComponent } from './connect-repo.component';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { SettingsService } from '@/app/services/settings.service';

describe('ConnectRepoComponent', () => {
  let fixture: ComponentFixture<ConnectRepoComponent>;
  let component: ConnectRepoComponent;
  let http_mock: HttpTestingController;

  const MOCK_REPO = { id: 'r1', owner: 'org', name: 'api', url: 'https://github.com/org/api', webhookConfigured: true, lastSync: '', status: 'active' };

  beforeEach(async () => {
    const settings_stub = { apiBaseUrl: 'http://localhost:8000' };
    await TestBed.configureTestingModule({
      imports: [ConnectRepoComponent, HttpClientTestingModule, ReactiveFormsModule],
      providers: [{ provide: SettingsService, useValue: settings_stub }],
    }).compileComponents();
    fixture = TestBed.createComponent(ConnectRepoComponent);
    component = fixture.componentInstance;
    http_mock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => { http_mock.verify(); });

  it('loads repos on init', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/repos').flush([MOCK_REPO]);
    tick();
    expect(component.repos.length).toBe(1);
    expect(component.loading).toBeFalse();
  }));

  it('connect() calls POST /repos with form values', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/repos').flush([]);
    tick();

    component.form.setValue({ repoUrl: 'https://github.com/org/api', githubToken: 'ghp_xxx' });
    component.connect();

    const req = http_mock.expectOne('http://localhost:8000/repos');
    expect(req.request.method).toBe('POST');
    req.flush({ ...MOCK_REPO, queued_scans: 2 });
    tick();
    expect(component.repos.length).toBe(1);
    expect(component.notice).toContain('Connected');
  }));

  it('shows error banner on connect failure', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/repos').flush([]);
    tick();

    component.form.setValue({ repoUrl: 'https://github.com/org/api', githubToken: 'ghp_xxx' });
    component.connect();
    http_mock.expectOne('http://localhost:8000/repos').flush('Forbidden', { status: 403, statusText: 'Forbidden' });
    tick();
    expect(component.error).toBeTruthy();
  }));

  it('connect() is blocked when form is invalid', () => {
    component.form.setValue({ repoUrl: '', githubToken: '' });
    component.connect();
    http_mock.expectNone('http://localhost:8000/repos');
  });
});
