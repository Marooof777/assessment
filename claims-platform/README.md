# Chubb APAC Claims Platform — take-home

Backend: **.NET 8 minimal API** (EF Core + SQLite, Kafka via Confluent.Kafka). Frontend: **Angular 17** (standalone, signals).

## Run locally
```bash
# 1. Backend  → http://localhost:5080  (Swagger at /swagger)
cd backend && dotnet test && dotnet run --project src/Claims.Api

# 2. Frontend → http://localhost:4200
cd frontend && npm install && npm start

# 3. (Optional) Kafka
docker compose up -d
dotnet run --project backend/src/Claims.Api -- --Kafka:Enabled=true
```
Use the user picker (top right) to switch between claimants, officers and a manager. Seed data is created on first start; delete `claims.db` to reset.

## What's built
- Claimant: report incident, track claims, answer information requests, see decisions + timeline.
- Officer: unassigned/my/all queue (oldest first), pick up, set reserve, request info, approve (≤ claimed), reject (reason required), settle.
- Manager/staff: workload per officer (open, awaiting claimant, oldest, closed 30d), outstanding exposure by market/type, unreserved count.
- Claim state machine in one class with unit tests (`backend/tests`).
- Transactional outbox → Kafka topic `claims.lifecycle.v1`, sample notification consumer.

See `docs/ARCHITECTURE.md` for decisions and `docs/AI_JOURNAL.md` for the AI log.
