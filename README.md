# SiteHours

Weekly timesheets for field crews, supervisor approval, and labour cost by project and cost code.

SiteHours models how a projects business captures labour: workers book hours against project cost codes, supervisors approve or reject each week, and approved hours roll up into cost reports at the rate in force when they were approved.

## Stack

- **API:** C#, .NET 10, ASP.NET Core minimal APIs, OpenAPI
- **Data:** SQL Server 2022, Entity Framework Core 10 (code-first migrations)
- **Front end:** Angular (`web/`)
- **Tests:** xUnit; integration tests against real SQL Server via Testcontainers
- **Delivery:** GitHub Actions CI, Docker Compose

## Getting started

Prerequisites: .NET 10 SDK, Docker, and Node.js LTS (for the front end).

```bash
cp .env.example .env                     # then set a strong MSSQL_SA_PASSWORD
docker compose up -d                     # starts SQL Server on localhost:1433

# Point the API at the database (stored outside the repo with user-secrets)
dotnet user-secrets set "ConnectionStrings:SiteHours" \
  "Server=localhost,1433;Database=SiteHours;User Id=sa;Password=<your password>;TrustServerCertificate=True" \
  --project src/SiteHours.Api

dotnet build
dotnet test                              # integration tests need Docker running
dotnet run --project src/SiteHours.Api   # OpenAPI document at /openapi/v1.json, health at /health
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

- [x] Solution skeleton, CI, architecture decisions
- [ ] Domain model, EF Core mappings, migrations, seed data; projects, cost codes and workers endpoints
- [ ] Timesheet entry and approval workflow; labour cost summary endpoint
- [ ] Angular: projects, weekly timesheet grid, approvals, cost report with chart
- [ ] Polish, screenshots, deployment

Possible extensions: overdue-timesheet reminders as a background service, role-based authentication, and a natural-language "ask about project costs" endpoint.

## How this was built

Built by directing AI coding agents. I set the architecture, domain rules and conventions (`CLAUDE.md`, `docs/domain.md`, `docs/adr/`), reviewed every change, and held the quality bar with tests and CI. Notable decisions are recorded in the ADRs.
