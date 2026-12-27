using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Projects;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Api.Features.Projects;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/projects").WithTags("Projects");

        group.MapGet("/", GetAll);
        group.MapGet("/{id:int}", GetById);
        group.MapPost("/", Create);
        group.MapPost("/{id:int}/activate", Activate);
        group.MapPost("/{id:int}/close", Close);

        return app;
    }

    private static async Task<Ok<List<ProjectResponse>>> GetAll(SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var projects = await db.Projects
            .AsNoTracking()
            .OrderBy(p => p.Code)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(projects.Select(ProjectResponse.From).ToList());
    }

    private static async Task<Results<Ok<ProjectResponse>, NotFound>> GetById(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

        return project is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(ProjectResponse.From(project));
    }

    private static async Task<Created<ProjectResponse>> Create(
        CreateProjectRequest request, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        // The domain constructor validates; bad input throws ArgumentException, which becomes a 400.
        var project = new Project(request.Code, request.Name, request.Client, request.StartDate, request.EndDate);

        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/projects/{project.Id}", ProjectResponse.From(project));
    }

    private static async Task<Results<Ok<ProjectResponse>, NotFound>> Activate(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
            return TypedResults.NotFound();

        project.Activate(); // a closed project throws DomainException, which becomes a 409
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ProjectResponse.From(project));
    }

    private static async Task<Results<Ok<ProjectResponse>, NotFound>> Close(
        int id, SiteHoursDbContext db, CancellationToken cancellationToken)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
            return TypedResults.NotFound();

        project.Close();
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ProjectResponse.From(project));
    }
}