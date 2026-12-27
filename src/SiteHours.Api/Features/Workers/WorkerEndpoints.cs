using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Workers;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Api.Features.Workers;

public static class WorkerEndpoints
{
    public static IEndpointRouteBuilder MapWorkerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/workers").WithTags("Workers");

        group.MapGet("/", GetAll);
        group.MapGet("/{id:int}", GetById);
        group.MapPost("/", Create);
        group.MapPut("/{id:int}/rate", ChangeRate);

        return app;
    }

    private static async Task<Ok<List<WorkerResponse>>> GetAll(SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var workers = await db.Workers
            .AsNoTracking()
            .OrderBy(w => w.EmployeeNumber)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(workers.Select(WorkerResponse.From).ToList());
    }

    private static async Task<Results<Ok<WorkerResponse>, NotFound>> GetById(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var worker = await db.Workers.AsNoTracking().SingleOrDefaultAsync(w => w.Id == id, cancellationToken);

        return worker is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(WorkerResponse.From(worker));
    }

    private static async Task<Created<WorkerResponse>> Create(
        CreateWorkerRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        // Text to enum. IsDefined also rejects numbers like "99", which TryParse would otherwise accept.
        if (!Enum.TryParse<WorkerRole>(request.Role, ignoreCase: true, out var role) || !Enum.IsDefined(role))
            throw new ArgumentException(
                $"'{request.Role}' isn't a valid role. Use one of: {string.Join(", ", Enum.GetNames<WorkerRole>())}.",
                nameof(request.Role));

        // Input validation that needs the database belongs here, not in the domain.
        if (request.SupervisorId is int supervisorId &&
            !await db.Workers.AnyAsync(w => w.Id == supervisorId, cancellationToken))
            throw new ArgumentException($"Supervisor {supervisorId} doesn't exist.", nameof(request.SupervisorId));

        var worker = new Worker(request.EmployeeNumber, request.FullName, role, request.HourlyRate, request.SupervisorId);

        db.Workers.Add(worker);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/workers/{worker.Id}", WorkerResponse.From(worker));
    }

    private static async Task<Results<Ok<WorkerResponse>, NotFound>> ChangeRate(
        int id, ChangeRateRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var worker = await db.Workers.SingleOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (worker is null)
            return TypedResults.NotFound();

        worker.ChangeRate(request.HourlyRate); // zero or negative throws, which becomes a 400
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(WorkerResponse.From(worker));
    }
}