using SiteHours.Domain.Common;

namespace SiteHours.Domain.Workers;

public enum WorkerRole { Labourer, Operator, Engineer, Supervisor }

public sealed class Worker
{
    public int Id { get; private set; }
    public string EmployeeNumber { get; private set; }
    public string FullName { get; private set; }
    public WorkerRole Role { get; private set; }
    public decimal HourlyRate { get; private set; }
    public int? SupervisorId { get; private set; }
    public bool IsActive { get; private set; }

    public Worker(string employeeNumber, string fullName, WorkerRole role, decimal hourlyRate, int? supervisorId = null)
    {
        EmployeeNumber = Guard.Required(employeeNumber, nameof(employeeNumber), maxLength: 20);
        FullName = Guard.Required(fullName, nameof(fullName), maxLength: 200);
        Role = role;
        ChangeRate(hourlyRate);
        if (supervisorId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(supervisorId), "Supervisor ID must be positive.");
        SupervisorId = supervisorId;
        IsActive = true;
    }

    private Worker()
    {
        EmployeeNumber = null!;
        FullName = null!;
    }

    public void ChangeRate(decimal newRate)
    {
        if (newRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(newRate), "Hourly rate must be positive.");
        
        HourlyRate = newRate;

    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

}