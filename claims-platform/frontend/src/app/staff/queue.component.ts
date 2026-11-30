import { Component, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../core/claims-api.service';
import { ClaimSummary } from '../core/models';

@Component({
  standalone: true, imports: [CurrencyPipe, RouterLink],
  template: `
    <h2>Work queue</h2>
    <div class="row" style="margin-bottom:12px">
      @for (f of filters; track f.key) {
        <button [class.secondary]="filter() !== f.key" (click)="load(f.key)">{{ f.label }}</button>
      }
    </div>
    <div class="card">
      <table>
        <tr><th>Reference</th><th>Market</th><th>Type</th><th>Status</th><th>Claimed</th><th>Reserve</th><th>Officer</th><th>Age</th><th></th></tr>
        @for (c of claims(); track c.id) {
          <tr>
            <td><a [routerLink]="['/claims', c.id]">{{ c.reference }}</a></td><td>{{ c.market }}</td><td>{{ c.type }}</td>
            <td><span class="badge">{{ c.status }}</span></td><td>{{ c.amountClaimed | currency }}</td>
            <td>{{ c.reserveAmount === null ? '—' : (c.reserveAmount | currency) }}</td>
            <td>{{ c.assignedOfficerId ?? 'Unassigned' }}</td><td>{{ c.ageDays }}d</td>
            <td>@if (!c.assignedOfficerId) { <button (click)="pickUp(c)">Pick up</button> }</td>
          </tr>
        } @empty { <tr><td colspan="9">Nothing here.</td></tr> }
      </table>
    </div>`,
})
export class QueueComponent {
  private api = inject(ClaimsApi);
  filters = [{ key: 'unassigned', label: 'Unassigned' }, { key: 'mine', label: 'My claims' }, { key: '', label: 'All' }];
  filter = signal('unassigned');
  claims = signal<ClaimSummary[]>([]);
  constructor() { this.load('unassigned'); }
  load(key: string) {
    this.filter.set(key);
    this.api.list(key ? { assignee: key } : {}).subscribe(c => this.claims.set(c));
  }
  pickUp(c: ClaimSummary) { this.api.action(c.id, 'assign').subscribe(() => this.load(this.filter())); }
}
