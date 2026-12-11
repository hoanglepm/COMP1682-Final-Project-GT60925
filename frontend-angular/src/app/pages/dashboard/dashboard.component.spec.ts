import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { DashboardComponent } from './dashboard.component';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { SettingsService } from '@/app/services/settings.service';

describe('DashboardComponent', () => {
  let fixture: ComponentFixture<DashboardComponent>;
  let component: DashboardComponent;
  let http_mock: HttpTestingController;

  beforeEach(async () => {
    const settings_stub = { apiBaseUrl: 'http://localhost:8000', settings: { apiBaseUrl: 'http://localhost:8000', ingestSecret: '', githubToken: '' }, save: jasmine.createSpy() };
    await TestBed.configureTestingModule({
      imports: [DashboardComponent, HttpClientTestingModule, RouterTestingModule],
      providers: [{ provide: SettingsService, useValue: settings_stub }],
    }).compileComponents();
    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    http_mock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => { http_mock.verify(); component.ngOnDestroy(); });

  it('shows loading state initially', () => {
    fixture.detectChanges();
    expect(component.loading).toBeTrue();
    http_mock.expectOne('http://localhost:8000/jobs').flush([]);
  });

  it('renders stats after data loads', fakeAsync(() => {
    fixture.detectChanges();
    const req = http_mock.expectOne('http://localhost:8000/jobs');
    req.flush([{ id: '1', status: 'done', result: { should_fail: false, count: 2 }, created_at: new Date().toISOString(), updated_at: new Date().toISOString(), repo: 'my-api', owner: 'org', pr_number: 1 }]);
    tick();
    fixture.detectChanges();
    expect(component.stats.prs_scanned).toBe(1);
    expect(component.stats.issues_detected).toBe(2);
    expect(component.loading).toBeFalse();
  }));

  it('shows error on API failure', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/jobs').flush('Error', { status: 500, statusText: 'Server Error' });
    tick();
    expect(component.error).toBeTruthy();
  }));
});
