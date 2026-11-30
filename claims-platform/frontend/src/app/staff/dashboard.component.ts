import { Component, inject } from '@angular/core';
import { AsyncPipe, CurrencyPipe, KeyValuePipe } from '@angular/common';
import { ClaimsApi } from '../core/claims-api.service';

@Component({
  standalone: true, imports: [AsyncPipe, CurrencyPipe, KeyValuePipe],
  template: `
    <h2>Team dashboard</h2>
    @if (exposure$ | async; as e) {
      <div class="grid">
        <div class="card"><div>Outstanding exposure</div><div class="stat">{{ e.total | currency }}</div></div>
        <div class="card"><div>Open claims without reserve</div><div class="stat">{{ e.unreserved }}</div></div>
      </div>
      <div class="card"><h3>Exposure by market</h3>
        <table><tr><th>Market</th><th>Open</th><th>Exposure</th></tr>
          @for (m of e.byMarket; track m.market) { <tr><td>{{ m.market }}</td><td>{{ m.count }}</td><td>{{ m.exposure | currency }}</td></tr> }
        </table></div>
    }
    @if (workload$ | async; as w) {
      <div class="card"><h3>Workload by officer</h3>
        <table><tr><th>Officer</th><th>Open</th><th>Awaiting claimant</th><th>Oldest</th><th>Closed (30d)</th></tr>
          @for (o of w.byOfficer; track o.officer) {
            <tr><td>{{ o.officer }}</td><td>{{ o.open }}</td><td>{{ o.awaitingClaimant }}</td><td>{{ o.oldestDays }}d</td><td>{{ o.closedLast30 }}</td></tr>
          }
        </table></div>
      <div class="card"><h3>By status</h3>
        <div class="row">@for (s of w.byStatus | keyvalue; track s.key) { <span class="badge">{{ s.key }}: {{ s.value }}</span> }</div></div>
    }`,
})
export class DashboardComponent {
  private api = inject(ClaimsApi);
  exposure$ = this.api.exposure();
  workload$ = this.api.workload();
}
