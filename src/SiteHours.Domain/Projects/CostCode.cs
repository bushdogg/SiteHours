using SiteHours.Domain.Common;

namespace SiteHours.Domain.Projects;

public sealed class CostCode
{
    public int Id { get; private set; }
    public int ProjectId { get; private set; }
    public string Code { get; private set; }
    public string Description { get; private set; }
    public bool IsActive { get; private set; }

    public CostCode(int projectId, string code, string description )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(projectId);
        ProjectId = projectId;
        Code = Guard.Required(code, nameof(code), maxLength: 30);
        Description = Guard.Required(description, nameof(description), maxLength: 200);
        IsActive = true;
    }

    // For EF Core only. The null! tells the compiler "trust me, EF fills these in".
    private CostCode()
    {
        Code = null!;
        Description = null!;
    }

    // R5 (cost-code half): hours can only be booked to an active cost code.
    public bool AcceptsTimesheetEntries => IsActive;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

}