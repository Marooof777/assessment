// Mirrors the backend DTOs (Endpoints/Dtos.cs). Backend owns the contract; see /swagger.
export type Role = 'Claimant' | 'Officer' | 'Manager';
export type ClaimStatus = 'Submitted' | 'UnderReview' | 'InfoRequested' | 'Approved' | 'Rejected' | 'Settled';
export interface ClaimSummary {
  id: string; reference: string; type: 'Motor' | 'Property'; market: string; status: ClaimStatus;
  amountClaimed: number; reserveAmount: number | null; assignedOfficerId: string | null;
  createdAt: string; updatedAt: string; ageDays: number;
}
export interface ClaimEvent { id: number; type: string; actorId: string; note: string | null; at: string; }
export interface InfoRequest { id: number; question: string; answer: string | null; askedAt: string; answeredAt: string | null; }
export interface ClaimDetail {
  summary: ClaimSummary; claimantId: string; policyNumber: string; incidentDate: string; description: string;
  decisionReason: string | null; settledAmount: number | null; history: ClaimEvent[]; infoRequests: InfoRequest[];
}
