import { Injectable } from '@angular/core';
import { MsalService, MsalBroadcastService } from '@azure/msal-angular';
import { AccountInfo, InteractionStatus } from '@azure/msal-browser';
import { Observable, combineLatest } from 'rxjs';
import { filter, map } from 'rxjs/operators';

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly isAuthenticated$: Observable<boolean>;
  readonly activeAccount$: Observable<AccountInfo | null>;

  constructor(
    private readonly msal: MsalService,
    private readonly broadcast: MsalBroadcastService,
  ) {
    const ready$ = this.broadcast.inProgress$.pipe(
      filter(s => s === InteractionStatus.None),
    );

    this.isAuthenticated$ = ready$.pipe(
      map(() => this.msal.instance.getAllAccounts().length > 0),
    );

    this.activeAccount$ = ready$.pipe(
      map(() => this.msal.instance.getAllAccounts()[0] ?? null),
    );
  }

  login(): void {
    this.msal.loginRedirect();
  }

  logout(): void {
    this.msal.logoutRedirect();
  }
}
