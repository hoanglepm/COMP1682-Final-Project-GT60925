import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '@/app/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule],
  template: `
    <ng-container *ngIf="auth.isAuthenticated$ | async; else sign_in_tpl">
      <span class="login__user">{{ (auth.activeAccount$ | async)?.username }}</span>
      <button class="login__btn" (click)="auth.logout()">Sign out</button>
    </ng-container>
    <ng-template #sign_in_tpl>
      <button class="login__btn login__btn--primary" (click)="auth.login()">Sign in</button>
    </ng-template>
  `,
  styles: [`
    :host { display: flex; align-items: center; gap: 10px; }
    .login__user { font-family: var(--font-ui); font-size: 13px; color: var(--color-text2); }
    .login__btn {
      padding: 5px 14px; border-radius: 7px; border: 1px solid var(--color-border2);
      background: transparent; color: var(--color-text2); font-family: var(--font-ui);
      font-size: 13px; cursor: pointer; transition: all 0.15s;
      &:hover { color: var(--color-text); background: var(--color-surface2); }
      &--primary { background: var(--color-blue); border-color: var(--color-blue); color: #fff; }
    }
  `],
})
export class LoginComponent {
  constructor(readonly auth: AuthService) {}
}
