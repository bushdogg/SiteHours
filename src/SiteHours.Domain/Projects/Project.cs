using SiteHours.Domain.Common;

namespace SiteHours.Domain.Projects;

public enum ProjectStatus { Planned, Active, OnHold, Closed }

public sealed class Project
{
    public int Id { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public string Client { get; private set; }
    public ProjectStatus Status { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    public Project(string code, string name, string client, DateOnly startDate, DateOnly? endDate = null)
    {
        Code = Require(code, nameof(code), maxLength: 20);
        Name = Require(name, nameof(name), maxLength: 200);
        Client = Require(client, nameof(client), maxLength: 200);
        SetDates(startDate, endDate);
        Status = ProjectStatus.Planned;
    }

    // For EF Core only. The null! tells the compiler "trust me, EF fills these in".
    private Project()
    {
        Code = null!;
        Name = null!;
        Client = null!;
    }

    // R5 needs this: hours can only be booked to active projects.
    public bool AcceptsTimesheetEntries => Status == ProjectStatus.Active;

    public void Activate()
    {
        if (Status == ProjectStatus.Closed)
            throw new DomainException($"Project {Code} is closed and can't be reactivated.");
        Status = ProjectStatus.Active;
    }

    public void PutOnHold()
    {
        if (Status != ProjectStatus.Active)
            throw new DomainException($"Only active projects can be put on hold. {Code} is {Status}.");
        Status = ProjectStatus.OnHold;
    }

    public void Close() => Status = ProjectStatus.Closed;

    public void SetDates(DateOnly startDate, DateOnly? endDate)
    {
        // Comparing with a null EndDate gives false, so "no end date" passes.
        if (endDate < startDate)
            throw new ArgumentException("End date can't be before start date.", nameof(endDate));
        StartDate = startDate;
        EndDate = endDate;
    }

    private static string Require(string value, string paramName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{paramName} can't be longer than {maxLength} characters.", paramName);
        return trimmed;
    }
}