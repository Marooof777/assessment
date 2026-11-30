import { Injectable, computed, signal } from '@angular/core';
import { Role } from './models';

export interface DemoUser { id: string; role: Role; name: string; }
export const DEMO_USERS: DemoUser[] = [
  { id: 'claimant-1', role: 'Claimant', name: 'Alice (claimant)' },
  { id: 'claimant-2', role: 'Claimant', name: 'Ben (claimant)' },
  { id: 'officer-1', role: 'Officer', name: 'Olivia (officer)' },
  { id: 'officer-2', role: 'Officer', name: 'Omar (officer)' },
  { id: 'manager-1', role: 'Manager', name: 'Maya (manager)' },
];

/** Demo login: picks a user; real build would use OIDC and read role from the token. */
@Injectable({ providedIn: 'root' })
export class SessionService {
  readonly user = signal<DemoUser>(DEMO_USERS[0]);
  readonly isStaff = computed(() => this.user().role !== 'Claimant');
  switchTo(id: string) { this.user.set(DEMO_USERS.find(u => u.id === id)!); }
}
