# ADR 0001: Solution structure and layering

- **Status:** Accepted
- **Date:** 2026-12-21

## Context

SiteHours is a small line-of-business application with real business rules (timesheet validation and an approval workflow). It needs to stay easy to read and change, and easy for AI coding agents to extend without drifting from the design.

## Decision

Three production projects with a one-way dependency direction, `Api → Infrastructure → Domain`:

- **SiteHours.Domain**: entities, enums and business rules. No framework or package references. Rules are enforced inside entity methods (for example `Timesheet.Submit()`), not in endpoints.
- **SiteHours.Infrastructure**: EF Core `DbContext`, entity mappings (`IEntityTypeConfiguration<T>`), migrations and seed data.
- **SiteHours.Api**: ASP.NET Core minimal APIs, organised by feature (`Features/Projects`, `Features/Timesheets`…). Request and response DTOs are records. Errors are returned as RFC 9457 problem details.

Endpoints use `SiteHoursDbContext` directly. There is no generic repository or mediator layer.

SQL Server is the database, accessed through EF Core 10. Package versions are managed centrally in `Directory.Packages.props`.

## Consequences

- Business rules can be unit tested without a database or web host.
- Integration tests run the real API against a real SQL Server (Testcontainers), so mapping and query problems surface in tests, not production.
- Skipping a repository layer means less code, at the cost of endpoints depending on EF Core. That's acceptable at this size and can be revisited if query logic starts repeating.

## Alternatives considered

- **Single project.** Simpler, but nothing stops business rules leaking into endpoints.
- **Full clean architecture with an Application layer and MediatR.** More structure than an app this size needs. It mainly adds indirection.
