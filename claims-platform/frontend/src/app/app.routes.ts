import { Routes } from '@angular/router';
import { claimantGuard, staffGuard } from './core/role.guard';

// One codebase, two lazily-loaded feature areas, gated by role.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'my-claims' },
  { path: 'my-claims', canActivate: [claimantGuard], loadComponent: () => import('./claimant/my-claims.component').then(m => m.MyClaimsComponent) },
  { path: 'new-claim', canActivate: [claimantGuard], loadComponent: () => import('./claimant/new-claim.component').then(m => m.NewClaimComponent) },
  { path: 'staff/queue', canActivate: [staffGuard], loadComponent: () => import('./staff/queue.component').then(m => m.QueueComponent) },
  { path: 'staff/dashboard', canActivate: [staffGuard], loadComponent: () => import('./staff/dashboard.component').then(m => m.DashboardComponent) },
  { path: 'claims/:id', loadComponent: () => import('./claim-detail.component').then(m => m.ClaimDetailComponent) },
  { path: '**', redirectTo: '' },
];
