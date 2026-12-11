import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { MsalService, MsalBroadcastService } from '@azure/msal-angular';
import { InteractionStatus } from '@azure/msal-browser';
import { Subject } from 'rxjs';

describe('AuthService', () => {
  let service: AuthService;
  let in_progress$: Subject<InteractionStatus>;
  let msal_stub: jasmine.SpyObj<MsalService>;

  beforeEach(() => {
    in_progress$ = new Subject<InteractionStatus>();
    msal_stub = jasmine.createSpyObj('MsalService', ['loginRedirect', 'logoutRedirect'], {
      instance: { getAllAccounts: jasmine.createSpy('getAllAccounts').and.returnValue([]) },
    });
    const broadcast_stub = { inProgress$: in_progress$.asObservable() };

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        { provide: MsalService, useValue: msal_stub },
        { provide: MsalBroadcastService, useValue: broadcast_stub },
      ],
    });
    service = TestBed.inject(AuthService);
  });

  it('creates the service', () => {
    expect(service).toBeTruthy();
  });

  it('isAuthenticated$ emits false when no accounts', (done) => {
    service.isAuthenticated$.subscribe(val => {
      expect(val).toBeFalse();
      done();
    });
    in_progress$.next(InteractionStatus.None);
  });

  it('isAuthenticated$ emits true when accounts present', (done) => {
    (msal_stub.instance.getAllAccounts as jasmine.Spy).and.returnValue([{ username: 'user@test.com' }]);
    service.isAuthenticated$.subscribe(val => {
      expect(val).toBeTrue();
      done();
    });
    in_progress$.next(InteractionStatus.None);
  });

  it('login() calls loginRedirect', () => {
    service.login();
    expect(msal_stub.loginRedirect).toHaveBeenCalled();
  });

  it('logout() calls logoutRedirect', () => {
    service.logout();
    expect(msal_stub.logoutRedirect).toHaveBeenCalled();
  });
});
