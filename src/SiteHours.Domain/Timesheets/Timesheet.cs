using SiteHours.Domain.Common;
using SiteHours.Domain.Projects;
using SiteHours.Domain.Workers;

namespace SiteHours.Domain.Timesheets;

public enum TimesheetStatus { Draft, Submitted, Approved, Rejected }

/// <summary>
/// Aggregate root: a worker's hours for one Monday-to-Sunday week.
/// All changes to lines and status go through this class, so the rules in docs/domain.md always hold.
/// R1 (one timesheet per worker per week) needs to see other timesheets, so it's enforced by a
/// unique index in the database and checked by the endpoint, not here.
/// </summary>
public sealed class Timesheet
{
    public const decimal MaxHoursPerDay = 24m;
    public const decimal HoursIncrement = 0.25m;

    private readonly List<TimesheetLine> _lines = [];

    public int Id { get; private set; }
    public int WorkerId { get; private set; }
    public DateOnly WeekStarting { get; private set; }
    public TimesheetStatus Status { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public int? ReviewedById { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public IReadOnlyList<TimesheetLine> Lines => _lines;
    public DateOnly WeekEnding => WeekStarting.AddDays(6);
    public decimal TotalHours => _lines.Sum(line => line.Hours);

    public Timesheet(int workerId, DateOnly weekStarting)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workerId);
        if (weekStarting.DayOfWeek != DayOfWeek.Monday)                                   // R2
            throw new ArgumentException("A timesheet week must start on a Monday.", nameof(weekStarting));

        WorkerId = workerId;
        WeekStarting = weekStarting;
        Status = TimesheetStatus.Draft;
    }

    private Timesheet() { }

    /// <remarks>The caller passes the cost code and the project it belongs to (loaded by costCode.ProjectId).</remarks>
    public TimesheetLine AddLine(Project project, CostCode costCode, DateOnly workDate, decimal hours, string? notes = null)
    {
        EnsureEditable();                                                                  // R6

        if (workDate < WeekStarting || workDate > WeekEnding)                              // R2
            throw new ArgumentException($"{workDate} isn't in the week starting {WeekStarting}.", nameof(workDate));

        if (hours <= 0 || hours % HoursIncrement != 0)                                     // R3
            throw new ArgumentOutOfRangeException(nameof(hours), "Hours must be positive and in quarter-hour steps.");

        if (!project.AcceptsTimesheetEntries)                                              // R5
            throw new DomainException($"Project {project.Code} isn't active, so hours can't be booked to it.");
        if (!costCode.AcceptsTimesheetEntries)                                             // R5
            throw new DomainException($"Cost code {costCode.Code} isn't active, so hours can't be booked to it.");

        var hoursThatDay = _lines.Where(line => line.WorkDate == workDate).Sum(line => line.Hours);
        if (hoursThatDay + hours > MaxHoursPerDay)                                         // R4
            throw new DomainException($"That would make {hoursThatDay + hours} hours on {workDate}; the maximum is {MaxHoursPerDay}.");

        var newLine = new TimesheetLine(costCode.Id, workDate, hours, notes);
        _lines.Add(newLine);
        return newLine;
    }

    public void RemoveLine(TimesheetLine line)
    {
        EnsureEditable();                                                                  // R6
        if (!_lines.Remove(line))
            throw new ArgumentException("That line isn't on this timesheet.", nameof(line));
    }

    public void Submit(DateTimeOffset now)
    {
        EnsureStatus(TimesheetStatus.Draft, "submitted");                                  // R8
        if (_lines.Count == 0)                                                             // R7
            throw new DomainException("A timesheet needs at least one line before it can be submitted.");

        Status = TimesheetStatus.Submitted;
        SubmittedAt = now;
    }

    /// <param name="worker">The worker this timesheet belongs to (loaded by WorkerId).</param>
    public void Approve(Worker worker, int approverId, DateTimeOffset now)
    {
        EnsureStatus(TimesheetStatus.Submitted, "approved");                               // R8
        EnsureCanReview(worker, approverId);                                               // R9

        foreach (var line in _lines)
            line.SnapshotRate(worker.HourlyRate);                                          // R11

        Status = TimesheetStatus.Approved;
        ReviewedById = approverId;
        ReviewedAt = now;
    }

    public void Reject(Worker worker, int reviewerId, string reason, DateTimeOffset now)
    {
        EnsureStatus(TimesheetStatus.Submitted, "rejected");                               // R8
        EnsureCanReview(worker, reviewerId);                                               // R9
        var trimmedReason = Guard.Required(reason, nameof(reason), maxLength: 500);        // R10

        Status = TimesheetStatus.Rejected;
        RejectionReason = trimmedReason;
        ReviewedById = reviewerId;
        ReviewedAt = now;
    }

    private void EnsureEditable()
    {
        if (Status is TimesheetStatus.Submitted or TimesheetStatus.Approved)
            throw new DomainException($"A {Status.ToString().ToLowerInvariant()} timesheet can't be changed.");

        if (Status == TimesheetStatus.Rejected)
            Status = TimesheetStatus.Draft;                                                // R6: editing reopens it
    }

    private void EnsureStatus(TimesheetStatus required, string action)
    {
        if (Status != required)
            throw new DomainException($"Only a {required.ToString().ToLowerInvariant()} timesheet can be {action}; this one is {Status.ToString().ToLowerInvariant()}.");
    }

    private void EnsureCanReview(Worker worker, int reviewerId)
    {
        if (reviewerId == WorkerId)
            throw new DomainException("Workers can't review their own timesheets.");
        if (worker.SupervisorId != reviewerId)
            throw new DomainException("Only the worker's supervisor can review this timesheet.");
    }
}