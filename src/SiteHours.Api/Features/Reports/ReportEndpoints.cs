using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Timesheets;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Api.Features.Reports;

public sealed record LabourCostRow(int ProjectId, string ProjectCode, string CostCode, decimal Hours, decimal Cost);

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports").WithTags("Reports").MapGet("/labour-cost", LabourCost);
        return app;
    }

    // Labour cost = hours x rate at approval, approved timesheets only, by project and cost code.
    private static async Task<Ok<List<LabourCostRow>>> LabourCost(
        [FromQuery(Name = "from")] DateOnly? fromDate,
        [FromQuery(Name = "to")] DateOnly? toDate,
        int? projectId,
        SiteHoursDbContext db,
        CancellationToken cancellationToken)
    {
        var lines =
            from timesheet in db.Timesheets
            where timesheet.Status == TimesheetStatus.Approved
            from line in timesheet.Lines
            join costCode in db.CostCodes on line.CostCodeId equals costCode.Id
            join project in db.Projects on costCode.ProjectId equals project.Id
            select new
            {
                ProjectId = project.Id,
                ProjectCode = project.Code,
                CostCode = costCode.Code,
                line.WorkDate,
                line.Hours,
                line.RateAtApproval,
            };

        if (fromDate is not null)
            lines = lines.Where(x => x.WorkDate >= fromDate);
        if (toDate is not null)
            lines = lines.Where(x => x.WorkDate <= toDate);
        if (projectId is not null)
            lines = lines.Where(x => x.ProjectId == projectId);

        var totals = await lines
            .GroupBy(x => new { x.ProjectId, x.ProjectCode, x.CostCode })
            .Select(g => new
            {
                g.Key.ProjectId,
                g.Key.ProjectCode,
                g.Key.CostCode,
                Hours = g.Sum(x => x.Hours),
                Cost = g.Sum(x => x.Hours * (x.RateAtApproval ?? 0m)),
            })
            .OrderBy(x => x.ProjectCode)
            .ThenBy(x => x.CostCode)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(totals
            .Select(t => new LabourCostRow(t.ProjectId, t.ProjectCode, t.CostCode, t.Hours, t.Cost))
            .ToList());
    }
}