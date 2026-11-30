import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { ClaimDetail, ClaimSummary } from './models';

const API = 'http://localhost:5080/api';

@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private http = inject(HttpClient);
  list(params: Record<string, string> = {}) { return this.http.get<ClaimSummary[]>(`${API}/claims`, { params }); }
  get(id: string) { return this.http.get<ClaimDetail>(`${API}/claims/${id}`); }
  submit(body: unknown) { return this.http.post<ClaimDetail>(`${API}/claims`, body); }
  action(id: string, action: string, body: unknown = {}) { return this.http.post<ClaimDetail>(`${API}/claims/${id}/${action}`, body); }
  workload() { return this.http.get<any>(`${API}/dashboard/workload`); }
  exposure() { return this.http.get<any>(`${API}/dashboard/exposure`); }
}
