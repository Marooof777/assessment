import { Component, inject } from '@angular/core';
import { AsyncPipe, CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../core/claims-api.service';

@Component({
  standalone: true, imports: [AsyncPipe, CurrencyPipe, DatePipe, RouterLink],
  template: `
    <h2>My claims</h2>
    <div class="card">
      <table>
        <tr><th>Reference</th><th>Type</th><th>Status</th><th>Claimed</th><th>Last update</th></tr>
        @for (c of claims$ | async; track c.id) {
          <tr>
            <td><a [routerLink]="['/claims', c.id]">{{ c.reference }}</a></td><td>{{ c.type }}</td>
            <td><span class="badge">{{ c.status === 'InfoRequested' ? 'Action needed' : c.status }}</span></td>
            <td>{{ c.amountClaimed | currency }}</td><td>{{ c.updatedAt | date:'medium' }}</td>
          </tr>
        } @empty { <tr><td colspan="5">No claims yet.</td></tr> }
      </table>
    </div>`,
})
export class MyClaimsComponent { claims$ = inject(ClaimsApi).list(); }
