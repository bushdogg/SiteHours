using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Common;
using SiteHours.Domain.Timesheets;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Api.Features.Timesheets;

public static class TimesheetEndpoints
{
    public static IEndpointRouteBuilder MapTimesheetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/timesheets").WithTags("Timesheets");

        group.MapGet("/", GetAll);
        group.MapGet("/{id:int}", GetById);
        group.MapPost("/", Create);
        group.MapPost("/{id:int}/lines", AddLine);
        group.MapDelete("/{id:int}/lines/{lineId:int}", RemoveLine);
        group.MapPost("/{id:int}/submit", Submit);
        group.MapPost("/{id:int}/approve", Approve);
        group.MapPost("/{id:int}/reject", Reject);

        return app;
    }

    // Every action loads the whole aggregate (the timesheet and all its lines) so the domain rules can see everything.
    private static Task<Timesheet?> LoadAsync(SiteHoursDbContext db, int id, CancellationToken cancellationToken) =>
        db.Timesheets.Include(t => t.Lines).SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    private static async Task<Ok<List<TimesheetResponse>>> GetAll(
        int? workerId, string? status, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var query = db.Timesheets.AsNoTracking().Include(t => t.Lines).AsQueryable();

        if (workerId is not null)
            query = query.Where(t => t.WorkerId == workerId);

        if (status is not null)
        {
            if (!Enum.TryParse<TimesheetStatus>(status, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                throw new ArgumentException($"'{status}' isn't a valid status.", nameof(status));
            query = query.Where(t => t.Status == parsed);
        }

        var timesheets = await query
            .OrderByDescending(t => t.WeekStarting)
            .ThenBy(t => t.WorkerId)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(timesheets.Select(TimesheetResponse.From).ToList());
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> GetById(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);

        return timesheet is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(TimesheetResponse.From(timesheet));
    }

    private static async Task<Created<TimesheetResponse>> Create(
        CreateTimesheetRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Workers.AnyAsync(w => w.Id == request.WorkerId, cancellationToken))
            throw new ArgumentException($"Worker {request.WorkerId} doesn't exist.", nameof(request.WorkerId));

        // R1. This check gives a clear message; the unique index still catches two requests racing past it.
        if (await db.Timesheets.AnyAsync(t => t.WorkerId == request.WorkerId && t.WeekStarting == request.WeekStarting, cancellationToken))
            throw new DomainException($"Worker {request.WorkerId} already has a timesheet for the week starting {request.WeekStarting}.");

        var timesheet = new Timesheet(request.WorkerId, request.WeekStarting);
        db.Timesheets.Add(timesheet);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/timesheets/{timesheet.Id}", TimesheetResponse.From(timesheet));
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> AddLine(
        int id, AddLineRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);
        if (timesheet is null)
            return TypedResults.NotFound();

        var costCode = await db.CostCodes.SingleOrDefaultAsync(c => c.Id == request.CostCodeId, cancellationToken)
            ?? throw new ArgumentException($"Cost code {request.CostCodeId} doesn't exist.", nameof(request.CostCodeId));
        var project = await db.Projects.SingleAsync(p => p.Id == costCode.ProjectId, cancellationToken);

        timesheet.AddLine(project, costCode, request.WorkDate, request.Hours, request.Notes); // rules R2-R6
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TimesheetResponse.From(timesheet));
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> RemoveLine(
        int id, int lineId, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);
        var line = timesheet?.Lines.SingleOrDefault(l => l.Id == lineId);
        if (timesheet is null || line is null)
            return TypedResults.NotFound();

        timesheet.RemoveLine(line); // R6: only while editable
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TimesheetResponse.From(timesheet));
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> Submit(
        int id, SiteHoursDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);
        if (timesheet is null)
            return TypedResults.NotFound();

        timesheet.Submit(clock.GetUtcNow()); // R7, R8
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TimesheetResponse.From(timesheet));
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> Approve(
        int id, ApproveTimesheetRequest request, SiteHoursDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);
        if (timesheet is null)
            return TypedResults.NotFound();

        var worker = await db.Workers.SingleAsync(w => w.Id == timesheet.WorkerId, cancellationToken);
        timesheet.Approve(worker, request.ApproverId, clock.GetUtcNow()); // R8, R9, R11
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TimesheetResponse.From(timesheet));
    }

    private static async Task<Results<Ok<TimesheetResponse>, NotFound>> Reject(
        int id, RejectTimesheetRequest request, SiteHoursDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var timesheet = await LoadAsync(db, id, cancellationToken);
        if (timesheet is null)
            return TypedResults.NotFound();

        var worker = await db.Workers.SingleAsync(w => w.Id == timesheet.WorkerId, cancellationToken);
        timesheet.Reject(worker, request.ReviewerId, request.Reason, clock.GetUtcNow()); // R8, R9, R10
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TimesheetResponse.From(timesheet));
    }
}
