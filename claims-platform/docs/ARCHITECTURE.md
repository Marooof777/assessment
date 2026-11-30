# Architecture & decisions

## Domain
- **Claim** (aggregate root): claimant, policy, market, type, amount claimed, reserve, status, assigned officer, decision.
- **ClaimEvent**: append-only audit timeline (who did what, when).
- **InfoRequest**: officer question → claimant answer.
- **OutboxMessage**: events waiting to go to Kafka.

```text
Submitted ──assign──▶ UnderReview ──approve──▶ Approved ──settle──▶ Settled
                         │   ▲  └──reject──▶ Rejected
              request-info│   │provide-info
                         ▼   │
                      InfoRequested ──reject──▶ Rejected
```

## One service, not many
A single Claims service (modular monolith). The claim lifecycle is one consistency boundary; splitting it
now would add network calls and distributed-transaction problems without a scaling need. Natural future
splits — **Notifications**, **Reporting/Exposure read model**, **Payments** — are exactly the things fed by Kafka,
so they can be extracted without touching the core.

## REST vs Kafka
| REST (sync) | Kafka (async) |
|---|---|
| Submitting a claim, every officer action, reads, dashboards — the user needs an immediate answer and validation errors (409 on illegal transitions). | `claims.lifecycle.v1` events after each state change: claimant notifications, future reporting/finance/fraud consumers. Nobody should wait on these. |

Events are written to an **outbox table in the same transaction** as the claim change and published by a
background worker (at-least-once, idempotent producer, keyed by claim id for per-claim ordering). This
avoids the "saved to DB but Kafka publish failed" dual-write bug. Consumers must be idempotent.

## Exposure
Outstanding exposure = sum over open claims of `reserve ?? amountClaimed`. Officers set a reserve once
assessed; "unreserved" count shows how much of the number is still a raw claimant estimate.

## Frontend
One Angular app, two lazy feature areas (`claimant/`, `staff/`) behind role guards; a shared claim-detail page
renders actions by role. An HTTP interceptor adds identity. The **backend owns the contract** (Swagger/OpenAPI);
`core/models.ts` mirrors it — next step is generating it from OpenAPI.

## Shortcuts (deliberate, time-boxed)
- Auth is header-based demo identity (`X-User-Id`, `X-Role`), not JWT/OIDC. Authorization is still enforced server-side.
- SQLite + `EnsureCreated` instead of Postgres + migrations; decimals stored as double in SQLite.
- Reference numbers use a row count (not safe under concurrency — would use a sequence).
- No optimistic concurrency token yet, no document upload, no currency per market, no pagination.
- Frontend polls on navigation rather than pushing updates (would add SSE/WebSocket fed by the Kafka consumer).

## Next with more time
JWT auth, Postgres + migrations, rowversion concurrency, integration tests with WebApplicationFactory +
Testcontainers Kafka, attachments to blob storage, SLA timers, generated API client, real-time status push.
