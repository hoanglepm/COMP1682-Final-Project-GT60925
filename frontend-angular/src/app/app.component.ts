import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MsalService } from '@azure/msal-angular';
import { LoginComponent } from './auth/login/login.component';

interface NavItem { path: string; label: string; icon: string; }

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, MatToolbarModule, MatButtonModule, LoginComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent {
  readonly nav_items: NavItem[] = [
    { path: '/',       label: 'Dashboard',    icon: '📊' },
    { path: '/connect', label: 'Connect Repos', icon: '🔗' },
    { path: '/queue',   label: 'Queue',         icon: '⏳' },
    { path: '/rag',     label: 'RAG Manager',   icon: '📚' },
  ];

  constructor(private readonly msal: MsalService) {
    this.msal.instance.initialize();
  }
}
