import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { QueueMonitorComponent } from './queue-monitor.component';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { RouterTestingModule } from '@angular/router/testing';
import { SettingsService } from '@/app/services/settings.service';

describe('QueueMonitorComponent', () => {
  let fixture: ComponentFixture<QueueMonitorComponent>;
  let component: QueueMonitorComponent;
  let http_mock: HttpTestingController;
  let router: Router;

  const MOCK_JOB = { id: 'job-123', status: 'done', result: { should_fail: false, count: 1, overall: 'pass' }, created_at: new Date().toISOString(), repo: 'api', owner: 'org', pr_number: 7 };

  beforeEach(async () => {
    const settings_stub = { apiBaseUrl: 'http://localhost:8000' };
    await TestBed.configureTestingModule({
      imports: [QueueMonitorComponent, HttpClientTestingModule, RouterTestingModule],
      providers: [{ provide: SettingsService, useValue: settings_stub }],
    }).compileComponents();
    fixture = TestBed.createComponent(QueueMonitorComponent);
    component = fixture.componentInstance;
    http_mock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => { http_mock.verify(); component.ngOnDestroy(); });

  it('loads jobs on init', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/jobs').flush([MOCK_JOB]);
    tick();
    expect(component.jobs.length).toBe(1);
    expect(component.jobs[0].id).toBe('job-123');
  }));

  it('navigates to result viewer on open_job', () => {
    const nav_spy = spyOn(router, 'navigate');
    component.open_job('job-abc');
    expect(nav_spy).toHaveBeenCalledWith(['/results', 'job-abc']);
  });

  it('clear resets jobs list', fakeAsync(() => {
    fixture.detectChanges();
    http_mock.expectOne('http://localhost:8000/jobs').flush([MOCK_JOB]);
    tick();
    component.clear();
    expect(component.jobs.length).toBe(0);
  }));

  it('status_class maps done to pass', () => {
    expect(component.status_class('done')).toBe('pass');
    expect(component.status_class('failed')).toBe('fail');
    expect(component.status_class('running')).toBe('running');
  });
});
