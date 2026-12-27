using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Projects;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Api.Features.CostCodes;

public static class CostCodeEndpoints
{
    public static IEndpointRouteBuilder MapCostCodeEndpoints(this IEndpointRouteBuilder app)
    {
        var underProject = app.MapGroup("/projects/{projectId:int}/cost-codes").WithTags("Cost codes");
        underProject.MapGet("/", GetForProject);
        underProject.MapPost("/", Create);

        var byId = app.MapGroup("/cost-codes").WithTags("Cost codes");
        byId.MapPost("/{id:int}/activate", Activate);
        byId.MapPost("/{id:int}/deactivate", Deactivate);

        return app;
    }

    private static async Task<Results<Ok<List<CostCodeResponse>>, NotFound>> GetForProject(
        int projectId, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var projectExists = await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);
        if (!projectExists)
            return TypedResults.NotFound();

        var costCodes = await db.CostCodes
            .AsNoTracking()
            .Where(c => c.ProjectId == projectId)
            .OrderBy(c => c.Code)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(costCodes.Select(CostCodeResponse.From).ToList());
    }

    private static async Task<Results<Created<CostCodeResponse>, NotFound>> Create(
        int projectId, CreateCostCodeRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var projectExists = await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);
        if (!projectExists)
            return TypedResults.NotFound();

        var costCode = new CostCode(projectId, request.Code, request.Description);
        db.CostCodes.Add(costCode);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/projects/{projectId}/cost-codes", CostCodeResponse.From(costCode));
    }

    private static async Task<Results<Ok<CostCodeResponse>, NotFound>> Activate(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var costCode = await db.CostCodes.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (costCode is null)
            return TypedResults.NotFound();

        costCode.Activate();
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(CostCodeResponse.From(costCode));
    }

    private static async Task<Results<Ok<CostCodeResponse>, NotFound>> Deactivate(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var costCode = await db.CostCodes.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (costCode is null)
            return TypedResults.NotFound();

        costCode.Deactivate();
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(CostCodeResponse.From(costCode));
    }
}