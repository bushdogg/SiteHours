using SiteHours.Domain.Workers;

namespace SiteHours.Api.Features.Workers;

public sealed record CreateWorkerRequest(
    string EmployeeNumber,
    string FullName,
    string Role,
    decimal HourlyRate,
    int? SupervisorId = null);

public sealed record ChangeRateRequest(decimal HourlyRate);

public sealed record WorkerResponse(
    int Id,
    string EmployeeNumber,
    string FullName,
    string Role,
    decimal HourlyRate,
    int? SupervisorId,
    bool IsActive)
{
    public static WorkerResponse From(Worker worker) => new(
        worker.Id,
        worker.EmployeeNumber,
        worker.FullName,
        worker.Role.ToString(),
        worker.HourlyRate,
        worker.SupervisorId,
        worker.IsActive);
}