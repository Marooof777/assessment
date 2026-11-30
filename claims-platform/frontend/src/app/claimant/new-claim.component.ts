import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ClaimsApi } from '../core/claims-api.service';

@Component({
  standalone: true, imports: [ReactiveFormsModule],
  template: `
    <h2>Report an incident</h2>
    <form class="card" [formGroup]="form" (ngSubmit)="submit()">
      <div class="grid">
        <label>Type<select formControlName="type"><option>Motor</option><option>Property</option></select></label>
        <label>Market<select formControlName="market">@for (m of markets; track m) {<option>{{ m }}</option>}</select></label>
        <label>Policy number<input formControlName="policyNumber" /></label>
        <label>Incident date<input type="date" formControlName="incidentDate" /></label>
        <label>Amount claimed<input type="number" formControlName="amountClaimed" /></label>
      </div>
      <label>What happened?<textarea rows="4" formControlName="description"></textarea></label>
      @if (error()) { <p class="error">{{ error() }}</p> }
      <button [disabled]="form.invalid || busy()">Submit claim</button>
    </form>`,
})
export class NewClaimComponent {
  private api = inject(ClaimsApi); private router = inject(Router);
  markets = ['SG', 'HK', 'AU', 'MY', 'TH', 'ID'];
  busy = signal(false); error = signal('');
  form = inject(FormBuilder).nonNullable.group({
    type: 'Motor', market: 'SG',
    policyNumber: ['', Validators.required], incidentDate: ['', Validators.required],
    amountClaimed: [0, [Validators.required, Validators.min(1)]], description: ['', Validators.required],
  });
  submit() {
    this.busy.set(true);
    this.api.submit(this.form.getRawValue()).subscribe({
      next: c => this.router.navigate(['/claims', c.summary.id]),
      error: e => { this.error.set(e.error?.errors ? Object.values(e.error.errors).join(' ') : 'Could not submit'); this.busy.set(false); },
    });
  }
}
