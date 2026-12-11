import { Routes } from '@angular/router';
import { MsalGuard } from '@azure/msal-angular';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/dashboard/dashboard.component').then(m => m.DashboardComponent) },
  { path: 'connect', canActivate: [MsalGuard], loadComponent: () => import('./pages/connect-repo/connect-repo.component').then(m => m.ConnectRepoComponent) },
  { path: 'queue', canActivate: [MsalGuard], loadComponent: () => import('./pages/queue-monitor/queue-monitor.component').then(m => m.QueueMonitorComponent) },
  { path: 'results/:jobId', canActivate: [MsalGuard], loadComponent: () => import('./pages/result-viewer/result-viewer.component').then(m => m.ResultViewerComponent) },
  { path: 'github-pr/:jobId', canActivate: [MsalGuard], loadComponent: () => import('./pages/github-pr-view/github-pr-view.component').then(m => m.GitHubPrViewComponent) },
  { path: 'rag', canActivate: [MsalGuard], loadComponent: () => import('./pages/rag-manager/rag-manager.component').then(m => m.RagManagerComponent) },
  { path: '**', redirectTo: '' },
];
