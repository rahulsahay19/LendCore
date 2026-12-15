import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'dashboard', loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent) },
  { path: 'drawdown', loadComponent: () => import('./features/drawdown/drawdown.component').then((m) => m.DrawdownComponent) },
  { path: 'approvals', loadComponent: () => import('./features/approvals/approvals.component').then((m) => m.ApprovalsComponent) },
  { path: 'customization', loadComponent: () => import('./features/customization/customization.component').then((m) => m.CustomizationComponent) },
  { path: 'parity', loadComponent: () => import('./features/parity/parity.component').then((m) => m.ParityComponent) },
  { path: 'audit', loadComponent: () => import('./features/audit/audit.component').then((m) => m.AuditComponent) },
  { path: '**', redirectTo: 'dashboard' },
];
