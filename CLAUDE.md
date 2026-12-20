# CLAUDE.md

Guidance for AI coding agents working in this repository. Read this and `docs/domain.md` before making changes.

## What this is

SiteHours: weekly timesheets for field workers, supervisor approval, and labour cost by project and cost code.
Back end is C# / .NET 10 / ASP.NET Core minimal APIs / EF Core 10 / SQL Server. Front end is Angular (in `web/`).

## Commands

```bash
docker compose up -d                 # SQL Server on localhost:1433 (needs .env, see README)
dotnet build                         # warnings are errors
dotnet test                          # unit + integration tests (integration needs Docker)
dotnet run --project src/SiteHours.Api
dotnet ef migrations add <Name> --project src/SiteHours.Infrastructure --startup-project src/SiteHours.Api
```

## Architecture rules (see docs/adr/0001)

- Dependencies go one way: `Api → Infrastructure → Domain`. Domain references nothing.
- Business rules live in domain entity methods, never in endpoints or EF configuration. Each rule in `docs/domain.md` (R1–R11) has at least one unit test that names it, e.g. `R4_rejects_more_than_24_hours_in_a_day`.
- Domain entities have private setters and enforce invariants in constructors and methods. Rule violations throw `DomainException` with a clear message.
- No EF attributes in the domain. Mappings go in `IEntityTypeConfiguration<T>` classes in Infrastructure.
- Endpoints: one static class per feature in `src/SiteHours.Api/Features/<Feature>/`, exposing `Map<Feature>Endpoints(this IEndpointRouteBuilder)` with a route group. DTOs are `record`s next to the endpoints.
- Errors are problem details: 400 for invalid input, 404 for not found, 409 for a `DomainException` caused by the current state (e.g. editing an approved timesheet).
- All I/O is async and accepts a `CancellationToken`.
- Money is `decimal`; dates without times are `DateOnly`; timestamps are `DateTimeOffset`.

## Testing

- Unit tests (`tests/SiteHours.UnitTests`) cover domain rules: fast, no database.
- Integration tests (`tests/SiteHours.IntegrationTests`) call the real API through `SiteHoursApiFactory`, which runs SQL Server in a container. Every endpoint gets a happy-path test and at least one failure-path test.
- Never delete, skip or weaken a test to make it pass. If a test looks wrong, stop and say why.

## Working agreement

- One feature per branch and pull request. Keep changes small and focused.
- Don't add NuGet or npm packages without asking first. Versions go in `Directory.Packages.props`.
- Record significant design decisions as a new ADR in `docs/adr/`.
- If a requirement in `docs/domain.md` is ambiguous, ask rather than guess.
- Keep the README's "How this was built" section up to date with notable decisions.
