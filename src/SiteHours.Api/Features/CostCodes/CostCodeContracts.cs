using SiteHours.Domain.Projects;

namespace SiteHours.Api.Features.CostCodes;

public sealed record CreateCostCodeRequest(string Code, string Description);

public sealed record CostCodeResponse(int Id, int ProjectId, string Code, string Description, bool IsActive)
{
    public static CostCodeResponse From(CostCode costCode) =>
        new(costCode.Id, costCode.ProjectId, costCode.Code, costCode.Description, costCode.IsActive);
}