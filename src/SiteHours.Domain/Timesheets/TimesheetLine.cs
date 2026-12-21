namespace SiteHours.Domain.Timesheets;

public sealed class TimesheetLine
{
    public const int NotesMaxLength = 500;

    public int Id { get; private set; }
    public int CostCodeId { get; private set; }
    public DateOnly WorkDate { get; private set; }
    public decimal Hours { get; private set; }
    public decimal? RateAtApproval { get; private set; }
    public string? Notes { get; private set; }

    // Labour cost is only known once the timesheet is approved (R11).
    public decimal? Cost => RateAtApproval * Hours;

    // internal: lines can only be created through Timesheet.AddLine, which enforces the rules.
    internal TimesheetLine(int costCodeId, DateOnly workDate, decimal hours, string? notes)
    {
        CostCodeId = costCodeId;
        WorkDate = workDate;
        Hours = hours;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (Notes?.Length > NotesMaxLength)
            throw new ArgumentException($"Notes can't be longer than {NotesMaxLength} characters.", nameof(notes));
    }

    private TimesheetLine() { }

    internal void SnapshotRate(decimal rate) => RateAtApproval = rate;
}