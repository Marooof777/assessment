Claims Platform

A small insurance-claims application. Claimants report incidents and track their claims; claims officers review, reserve, approve, reject and settle them; managers see workload and financial exposure.

Stack: .NET 8 minimal API (EF Core + SQLite) · Angular 17 (standalone components, signals) · Kafka (optional) · xUnit tests

1. What it does
Role	What they can do
Claimant	Report an incident, see their claims, answer information requests, read decisions and the timeline
Officer	See the queue (unassigned / mine / all, oldest first), pick up a claim, set a reserve, request more info, approve (never above the amount claimed), reject (reason required), settle
Manager	Dashboard: workload per officer, outstanding exposure by market and claim type, count of unreserved claims
Claim lifecycle
text
Submitted ──assign──▶ UnderReview ──approve──▶ Approved ──settle──▶ Settled
                         │   ▲  └──reject──▶ Rejected
              request-info│   │provide-info
                         ▼   │
                      InfoRequested ──reject──▶ Rejected

Illegal moves (for example approving a claim that is still waiting on the claimant) return HTTP 409.

2. How to run it
Prerequisites
.NET 8 SDK
Node.js 18+ (includes npm)
Docker is optional, only needed for Kafka
Step 1: Start the backend
bash
cd backend
dotnet test tests/Claims.Tests          # run the unit tests first
dotnet run --project src/Claims.Api     # API on http://localhost:5080
Swagger UI: http://localhost:5080/swagger
Health check: http://localhost:5080/health
The SQLite database (claims.db) and 12 sample claims are created automatically on first start. Delete claims.db to reset.
Step 2: Start the frontend (second terminal)
bash
cd frontend
npm install
npm start                                # app on http://localhost:4200
Step 3: Try it

Open http://localhost:4200 and use the user picker (top right) to switch identity:

User	Role
Alice, Ben	Claimant
Olivia, Omar	Officer
Maya	Manager

Suggested walkthrough:

As Alice, submit a new claim.
Switch to Olivia, pick it up from the queue, set a reserve and request more information.
Switch back to Alice and answer the request.
As Olivia, approve and then settle the claim.
As Maya, open the dashboard and see the workload and exposure numbers.
Step 4 (optional): Run with Kafka
bash
docker compose up -d
dotnet run --project backend/src/Claims.Api -- --Kafka:Enabled=true

Without Kafka the app works normally; events are written to the log instead.

3. Why I built it this way
One service instead of microservices

Every write touches the same claim, so the claim lifecycle is a single consistency boundary. Splitting it into several services would add network calls and distributed-transaction problems with no real benefit at this size. Notifications, reporting and payments are the natural pieces to split out later, and Kafka events are the seam that lets that happen without touching the core.

REST for actions, Kafka for events
REST (synchronous): submitting a claim, every officer action, reads and dashboards. The user is waiting and needs an immediate answer or a validation error.
Kafka (asynchronous): a claims.lifecycle.v1 event after each state change, for things nobody should wait on, such as notifications. Events are keyed by claim id so the events of one claim stay in order.
Transactional outbox

Calling Kafka directly inside the HTTP handler is a dual write: the database save can succeed while the publish fails, or the other way around. Instead, the event is saved to an outbox table in the same transaction as the claim change, and a background worker publishes it. This gives at-least-once delivery, so consumers must be idempotent.

Kafka is optional

The app has to start on any machine, and a reviewer should not need Docker just to try it. Kafka:Enabled=false (the default) logs events instead of publishing them.

Workflow rules in one class

All state-transition rules live in ClaimWorkflow instead of being spread across endpoints. That keeps them in one place and makes them easy to unit test. Rules enforced:

Only the assigned officer can act on a claim
Approved amount cannot exceed the amount claimed
Rejection requires a reason
Approval is blocked while waiting on the claimant
Exposure = reserve, else claimed amount

Outstanding exposure is the sum over open claims of reserve ?? amountClaimed. The unreserved count shows how much of that number is still just the claimant's own estimate.

Angular: standalone, signals, lazy routes, guards

One app serves both claimants and staff. Routes are lazy-loaded per role and protected by role guards. A shared claim-detail screen shows only the actions allowed for the current role. An HTTP interceptor attaches the identity headers. Signals keep state handling simple without extra libraries.

Demo identity instead of full authentication

Auth uses headers (X-User-Id, X-Role) read through a single CurrentUser record, so swapping in JWT/OIDC later only touches one place. Authorization is still enforced on the server, not just in the UI.

SQLite

Zero setup, one file, ideal for a project anyone can run locally.

4. Project structure
text
backend/
  src/Claims.Api/
    Domain/        Claim, ClaimWorkflow (state machine)
    Endpoints/     Claim and dashboard routes, DTOs, CurrentUser
    Data/          EF Core DbContext, seed data
    Messaging/     Outbox publisher, Kafka events, sample consumer
  tests/Claims.Tests/   xUnit tests for the workflow rules
frontend/src/app/
  claimant/        My claims, new claim
  staff/           Queue, dashboard
  core/            Models, API service, session, interceptor, guard
docs/
  ARCHITECTURE.md  Design decisions in more detail
  AI_JOURNAL.md    Log of how AI assistance was used
docker-compose.yml Optional Kafka
5. Main API endpoints
Method	Path	Purpose
POST	/api/claims	Submit a claim
GET	/api/claims	List claims (filter by status / assignee)
GET	/api/claims/{id}	Claim detail with timeline
POST	/api/claims/{id}/...	Workflow actions (assign, reserve, request-info, provide-info, approve, reject, settle)
GET	/api/dashboard/workload	Workload per officer
GET	/api/dashboard/exposure	Exposure by market and type

Full, accurate details are in Swagger at /swagger.

6. Known shortcuts and next steps

Deliberate trade-offs for a time-boxed build:

Header-based demo identity, not JWT/OIDC
SQLite with EnsureCreated, no migrations
Reference numbers use a row count (not safe under concurrency; a sequence would be)
No optimistic concurrency, document upload, pagination or per-market currency
The frontend refreshes on navigation instead of receiving live updates

With more time:

Real authentication and per-market authorization
Postgres with migrations and a row-version concurrency token
Integration tests with WebApplicationFactory and a Kafka test container
Live status updates (SSE/WebSocket) fed by the Kafka consumer
Attachments in blob storage, SLA timers, a generated API client

See docs/ARCHITECTURE.md for the design decisions and docs/AI_JOURNAL.md for the AI usage log.
