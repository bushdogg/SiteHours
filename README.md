# SiteHours

Weekly timesheets for field crews, supervisor approval, and labour cost by project and cost code.

SiteHours models how a projects business captures labour: workers book hours against project cost codes, supervisors approve or reject each week, and approved hours roll up into cost at the rate in force when they were approved.

## What's built

- **Domain model** with 11 business rules ([docs/domain.md](docs/domain.md)), including a Draft → Submitted → Approved/Rejected workflow, a 24-hour daily limit, supervisor-only approval, and pay rates snapshotted at approval so historical cost never changes.
- **REST API** (ASP.NET Core minimal APIs) with consistent RFC 9457 problem-details errors: 400 for invalid input, 404 for missing records, 409 for actions the current state doesn't allow or duplicate keys.
- **Angular front end**: a weekly timesheet grid, supervisor approvals, a labour-cost report, project status, and a workers and rates admin page. Every business rule is enforced by the API; the front end shows the API's own messages.
- **SQL Server schema** via EF Core migrations, with unique indexes enforcing rules such as one timesheet per worker per week.
- **Automated tests**: unit tests for every domain rule, integration tests that run the real API against SQL Server in a container (Testcontainers), and front-end unit tests.
- **CI** on every pull request (GitHub Actions): .NET build and tests, Angular build and tests.

## API

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/projects` · `/projects/{id}` | List, get or create projects |
| POST | `/projects/{id}/activate` · `/close` | Change project status |
| GET / POST | `/projects/{projectId}/cost-codes` | List or add a project's cost codes |
| POST | `/cost-codes/{id}/activate` · `/deactivate` | Change cost code status |
| GET / POST | `/workers` · `/workers/{id}` | List, get or create workers |
| PUT | `/workers/{id}/rate` | Change a worker's hourly rate |
| GET / POST | `/timesheets` · `/timesheets/{id}` | List (filter by worker or status), get or create timesheets |
| POST / DELETE | `/timesheets/{id}/lines` · `/lines/{lineId}` | Add or remove hours |
| POST | `/timesheets/{id}/submit` · `/approve` · `/reject` | Approval workflow |
| GET | `/reports/labour-cost` | Approved hours and cost by project and cost code (`from`, `to`, `projectId`) |
| GET | `/health` | Health check |

The OpenAPI document is served at `/openapi/v1.json` in development.

## Stack

C# · .NET 10 · ASP.NET Core · Entity Framework Core 10 · SQL Server 2022 · Angular · TypeScript · xUnit · Testcontainers · Docker · GitHub Actions

## Getting started

Prerequisites: .NET 10 SDK, Docker, and Node.js 24.

```bash
cp .env.example .env                     # then set a strong MSSQL_SA_PASSWORD
docker compose up -d                     # SQL Server on localhost:1433

dotnet user-secrets set "ConnectionStrings:SiteHours" \
  "Server=localhost,1433;Database=SiteHours;User Id=sa;Password=<your password>;TrustServerCertificate=True" \
  --project src/SiteHours.Api

dotnet test                              # integration tests need Docker running
dotnet run --project src/SiteHours.Api   # migrates and seeds sample data in development
```

In a second terminal, start the front end (it proxies `/api` to the API on port 5089):

```bash
cd web
npm install
npm start                                # http://localhost:4200
```

## Project structure

```
src/
  SiteHours.Domain          Entities and business rules (no dependencies)
  SiteHours.Infrastructure  EF Core DbContext, mappings, migrations, seed data
  SiteHours.Api             Minimal API endpoints, grouped by feature
tests/
  SiteHours.UnitTests         Domain rule tests
  SiteHours.IntegrationTests  API tests against SQL Server in a container
web/                        Angular front end
docs/
  domain.md                 Domain model and business rules (R1–R11)
  adr/                      Architecture decision records
```

## Roadmap

- [x] Domain model, rules and unit tests
- [x] EF Core schema, migrations and seed data
- [x] API: projects, cost codes, workers, timesheet workflow, labour-cost report
- [x] Angular front end: timesheet grid, approvals, report, projects, rates admin
- [ ] Authentication and role-based authorisation (worker, supervisor, admin)
- [ ] Background service for overdue-timesheet reminders
- [ ] Deployment

## How this was built

Built with an AI coding assistant: design decisions recorded as [ADRs](docs/adr/), conventions in [CLAUDE.md](CLAUDE.md), every change reviewed, tested and merged through a pull request with CI.