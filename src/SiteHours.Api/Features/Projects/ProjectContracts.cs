using SiteHours.Domain.Projects;

namespace SiteHours.Api.Features.Projects;

public sealed record CreateProjectRequest(
    string Code,
    string Name,
    string Client,
    DateOnly StartDate,
    DateOnly? EndDate = null);

public sealed record ProjectResponse(
    int Id,
    string Code,
    string Name,
    string Client,
    string Status,
    DateOnly StartDate,
    DateOnly? EndDate)
{
    public static ProjectResponse From(Project project) => new(
        project.Id,
        project.Code,
        project.Name,
        project.Client,
        project.Status.ToString(),
        project.StartDate,
        project.EndDate);
}