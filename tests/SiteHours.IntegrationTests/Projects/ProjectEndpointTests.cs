using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SiteHours.Api.Features.Projects;
using SiteHours.IntegrationTests.Infrastructure;

namespace SiteHours.IntegrationTests.Projects;

[Collection(ApiCollection.Name)]
public sealed class ProjectEndpointTests(SiteHoursApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    // Tests share one database, so each test uses its own unique project code.
    private static string UniqueCode() => $"T-{Guid.NewGuid():N}"[..12];

    private static CreateProjectRequest NewProject(string? code = null) =>
        new(code ?? UniqueCode(), "Test project", "Test client", new DateOnly(2027, 1, 4));

    private async Task<ProjectResponse> CreateProjectAsync()
    {
        var response = await _client.PostAsJsonAsync("/projects", NewProject());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!;
    }

    [Fact]
    public async Task Create_returns_201_with_location_and_a_planned_project()
    {
        var request = NewProject();

        var response = await _client.PostAsJsonAsync("/projects", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        Assert.NotNull(project);
        Assert.Equal(request.Code, project.Code);
        Assert.Equal("Planned", project.Status);
        Assert.Equal($"/projects/{project.Id}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Create_with_empty_code_returns_400_problem_details()
    {
        var response = await _client.PostAsJsonAsync("/projects", NewProject(code: ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(400, problem?.Status);
    }

    [Fact]
    public async Task Create_with_duplicate_code_returns_409()
    {
        var code = UniqueCode();
        await _client.PostAsJsonAsync("/projects", NewProject(code));

        var response = await _client.PostAsJsonAsync("/projects", NewProject(code));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Get_by_id_returns_the_project()
    {
        var created = await CreateProjectAsync();

        var project = await _client.GetFromJsonAsync<ProjectResponse>($"/projects/{created.Id}");

        Assert.Equal(created, project);
    }

    [Fact]
    public async Task Get_unknown_project_returns_404()
    {
        var response = await _client.GetAsync("/projects/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Activate_makes_the_project_active()
    {
        var created = await CreateProjectAsync();

        var response = await _client.PostAsync($"/projects/{created.Id}/activate", null);

        response.EnsureSuccessStatusCode();
        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        Assert.Equal("Active", project?.Status);
    }

    [Fact]
    public async Task Activating_a_closed_project_returns_409()
    {
        var created = await CreateProjectAsync();
        await _client.PostAsync($"/projects/{created.Id}/close", null);

        var response = await _client.PostAsync($"/projects/{created.Id}/activate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}