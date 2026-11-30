# AI working journal

My running log while building the claims platform. I used an AI coding assistant as the main way of writing code; this records what I asked, what I kept, what I pushed back on and what I overrode.

## Session 1 — Understanding the problem (~20 min)

**Asked:** "Read this brief and list the core entities, possible service boundaries, and which interactions should be REST vs Kafka."

**Got:** Claim, ClaimEvent (audit trail), InfoRequest, plus Policy/Customer/Payment entities.

**Decision:** Accepted the first three. Dropped Policy/Customer/Payment: nothing in the brief needs them and they would eat time. A claim stores claimant id and market directly.

## Session 2 — One service or many (~10 min)

**Asked:** "Should this be split into claims, notifications and reporting services?"

**Got:** A recommendation for three microservices.

**Overrode:** I kept one service. Every write touches the same claim aggregate, so splitting would add distributed consistency problems without a real benefit at this size. Kafka events give the seam where notifications/reporting can be split out later.

## Session 3 — REST vs Kafka (~15 min)

**Decided:** Anything the user waits for (submit, assign, approve, reject, dashboard reads) is REST, because the UI needs an immediate answer and validation errors. Lifecycle changes are published to Kafka (`claims.lifecycle.v1`, keyed by claim id so events for one claim stay ordered) for downstream consumers such as notifications.

**Challenged:** The first version the AI wrote called the Kafka producer inside the HTTP handler. That is a dual write — the DB save can succeed and the publish fail, or the other way round. I asked for a transactional outbox: the event is saved in the same transaction as the claim, and a background worker publishes it.

**Overrode:** Kafka made optional with `Kafka:Enabled`. The brief says the app must start locally, and I didn't want a reviewer to need Docker just to try it. When disabled, the publisher logs the event instead.

## Session 4 — Workflow rules (~30 min)

**Asked:** "Implement the claim state machine: Submitted → UnderReview → Approved → Settled, with InfoRequested and Rejected."

**Challenged:** The AI put the rule checks in each endpoint. I had them moved into a single `ClaimWorkflow` class so they're in one place and unit-testable.

**Added myself:**
- Only the assigned officer can act on a claim.
- Approved amount cannot exceed the claimed amount.
- Rejection must include a reason.
- Approve is blocked while waiting on the claimant (returns 409).

Wrote 8 xunit tests around these rules; all pass.

## Session 5 — Exposure and dashboard (~20 min)

**Got:** The AI measured exposure as the sum of claimed amounts.

**Changed:** Exposure uses the reserve when an officer has set one, otherwise the claimed amount. I also added an "unreserved claims" count so a manager can see how much of the number is just the claimant's estimate. Dashboard shows workload per officer and exposure by market and claim type.

## Session 6 — Auth (~5 min)

**Got:** A proposal for full JWT + ASP.NET Identity.

**Deferred:** Out of scope for a 2–3h sprint. I used demo identity headers (`X-User-Id`, `X-Role`) read through one `CurrentUser` record, so swapping in real auth only touches that one place. Listed as a known shortcut.

## Session 7 — Frontend (~40 min)

**Asked:** "One Angular app for claimants and staff — how should it be structured?"

**Accepted:** One app with lazy-loaded routes per role and route guards, as the brief requires a single application. Shared claim-detail screen shows only the actions allowed for the current role.

**Trimmed:** I kept the frontend to the core journey (submit, track, respond to info request; queue, act, dashboard). Backend quality was the priority.

## What I'd do next
- Real authentication and per-market authorisation.
- Push status updates to the browser (SSE/WebSocket fed by the Kafka consumer) instead of refresh.
- Integration tests against a real Kafka container.
- Postgres instead of SQLite, plus migrations.
