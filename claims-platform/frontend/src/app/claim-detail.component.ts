import { Component, Input, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ClaimsApi } from './core/claims-api.service';
import { SessionService } from './core/session.service';
import { ClaimDetail } from './core/models';

@Component({
  standalone: true, imports: [CurrencyPipe, DatePipe, FormsModule],
  template: `
    @if (claim(); as c) {
      <h2>{{ c.summary.reference }} <span class="badge">{{ c.summary.status }}</span></h2>
      <div class="card grid">
        <div><small>Type</small><div>{{ c.summary.type }} · {{ c.summary.market }}</div></div>
        <div><small>Policy</small><div>{{ c.policyNumber }}</div></div>
        <div><small>Incident</small><div>{{ c.incidentDate }}</div></div>
        <div><small>Claimed</small><div>{{ c.summary.amountClaimed | currency }}</div></div>
        @if (session.isStaff()) { <div><small>Reserve</small><div>{{ c.summary.reserveAmount ?? '—' }}</div></div> }
        @if (c.settledAmount) { <div><small>Settled</small><div>{{ c.settledAmount | currency }}</div></div> }
      </div>
      <div class="card"><p>{{ c.description }}</p>
        @if (c.decisionReason) { <p><strong>Decision:</strong> {{ c.decisionReason }}</p> }</div>

      @if (!session.isStaff() && c.summary.status === 'InfoRequested') {
        <div class="card"><h3>We need more information</h3>
          <p>{{ openQuestion(c) }}</p>
          <textarea rows="3" [(ngModel)]="text"></textarea><br><br>
          <button (click)="act('provide-info', { text })">Send</button></div>
      }

      @if (session.isStaff() && mine(c)) {
        <div class="card"><h3>Actions</h3>
          <div class="row">
            <label style="flex:1">Amount<input type="number" [(ngModel)]="amount" /></label>
            <label style="flex:2">Note / reason / question<input [(ngModel)]="text" /></label>
          </div>
          <div class="row">
            @if (c.summary.status === 'UnderReview') {
              <button class="secondary" (click)="act('reserve', { amount })">Set reserve</button>
              <button class="secondary" (click)="act('request-info', { text })">Request info</button>
              <button (click)="act('approve', { amount, reason: text })">Approve</button>
              <button (click)="act('reject', { text })">Reject</button>
            }
            @if (c.summary.status === 'InfoRequested') { <button (click)="act('reject', { text })">Reject</button> }
            @if (c.summary.status === 'Approved') { <button (click)="act('settle')">Mark settled</button> }
          </div></div>
      }
      @if (session.isStaff() && !c.summary.assignedOfficerId) { <button (click)="act('assign')">Pick up claim</button> }
      @if (error()) { <p class="error">{{ error() }}</p> }

      <div class="card"><h3>Timeline</h3>
        <table>@for (h of c.history; track h.id) {
          <tr><td>{{ h.at | date:'medium' }}</td><td>{{ h.type }}</td><td>{{ h.actorId }}</td><td>{{ h.note }}</td></tr>
        }</table></div>
    }`,
})
export class ClaimDetailComponent implements OnInit {
  @Input() id!: string;
  private api = inject(ClaimsApi);
  session = inject(SessionService);
  claim = signal<ClaimDetail | null>(null);
  error = signal('');
  text = ''; amount = 0;
  ngOnInit() { this.api.get(this.id).subscribe(c => this.claim.set(c)); }
  mine(c: ClaimDetail) { return c.summary.assignedOfficerId === this.session.user().id; }
  openQuestion(c: ClaimDetail) { return c.infoRequests.find(r => !r.answer)?.question; }
  act(action: string, body: unknown = {}) {
    this.error.set('');
    this.api.action(this.id, action, body).subscribe({
      next: c => { this.claim.set(c); this.text = ''; },
      error: e => this.error.set(e.error?.detail ?? 'Action failed'),
    });
  }
}
