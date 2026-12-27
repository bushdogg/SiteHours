using SiteHours.Domain.Timesheets;

namespace SiteHours.Api.Features.Timesheets;

public sealed record CreateTimesheetRequest(int WorkerId, DateOnly WeekStarting);

public sealed record AddLineRequest(int CostCodeId, DateOnly WorkDate, decimal Hours, string? Notes = null);

public sealed record ApproveTimesheetRequest(int ApproverId);

public sealed record RejectTimesheetRequest(int ReviewerId, string Reason);

public sealed record TimesheetLineResponse(
    int Id,
    int CostCodeId,
    DateOnly WorkDate,
    decimal Hours,
    decimal? RateAtApproval,
    decimal? Cost,
    string? Notes)
{
    public static TimesheetLineResponse From(TimesheetLine line) => new(
        line.Id, line.CostCodeId, line.WorkDate, line.Hours, line.RateAtApproval, line.Cost, line.Notes);
}

public sealed record TimesheetResponse(
    int Id,
    int WorkerId,
    DateOnly WeekStarting,
    string Status,
    decimal TotalHours,
    DateTimeOffset? SubmittedAt,
    int? ReviewedById,
    DateTimeOffset? ReviewedAt,
    string? RejectionReason,
    List<TimesheetLineResponse> Lines)
{
    public static TimesheetResponse From(Timesheet timesheet) => new(
        timesheet.Id,
        timesheet.WorkerId,
        timesheet.WeekStarting,
        timesheet.Status.ToString(),
        timesheet.TotalHours,
        timesheet.SubmittedAt,
        timesheet.ReviewedById,
        timesheet.ReviewedAt,
        timesheet.RejectionReason,
        timesheet.Lines.OrderBy(l => l.WorkDate).ThenBy(l => l.Id).Select(TimesheetLineResponse.From).ToList());
}