using System.Net;
using System.Net.Http.Json;
using SiteHours.Api.Features.CostCodes;
using SiteHours.Api.Features.Projects;
using SiteHours.IntegrationTests.Infrastructure;

namespace SiteHours.IntegrationTests.CostCodes;

[Collection(ApiCollection.Name)]
public sealed class CostCodeEndpointTests(SiteHoursApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string UniqueCode() => $"T-{Guid.NewGuid():N}"[..12];

    private async Task<ProjectResponse> CreateProjectAsync()
    {
        var request = new CreateProjectRequest(UniqueCode(), "Test project", "Test client", new DateOnly(2027, 1, 4));
        var response = await _client.PostAsJsonAsync("/projects", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!;
    }

    private async Task<CostCodeResponse> CreateCostCodeAsync(int projectId, string code)
    {
        var response = await _client.PostAsJsonAsync(
            $"/projects/{projectId}/cost-codes", new CreateCostCodeRequest(code, "Test cost code"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CostCodeResponse>())!;
    }

    [Fact]
    public async Task Create_for_existing_project_returns_201()
    {
        var project = await CreateProjectAsync();

        var response = await _client.PostAsJsonAsync(
            $"/projects/{project.Id}/cost-codes", new CreateCostCodeRequest("EARTH", "Earthworks"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var costCode = await response.Content.ReadFromJsonAsync<CostCodeResponse>();
        Assert.Equal(project.Id, costCode?.ProjectId);
        Assert.True(costCode?.IsActive);
    }

    [Fact]
    public async Task Create_for_missing_project_returns_404()
    {
        var response = await _client.PostAsJsonAsync(
            "/projects/999999/cost-codes", new CreateCostCodeRequest("EARTH", "Earthworks"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Duplicate_code_on_the_same_project_returns_409()
    {
        var project = await CreateProjectAsync();
        await CreateCostCodeAsync(project.Id, "EARTH");

        var response = await _client.PostAsJsonAsync(
            $"/projects/{project.Id}/cost-codes", new CreateCostCodeRequest("EARTH", "Earthworks again"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Same_code_on_different_projects_is_allowed()
    {
        var first = await CreateProjectAsync();
        var second = await CreateProjectAsync();

        var a = await CreateCostCodeAsync(first.Id, "EARTH");
        var b = await CreateCostCodeAsync(second.Id, "EARTH");

        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public async Task List_returns_the_projects_cost_codes()
    {
        var project = await CreateProjectAsync();
        await CreateCostCodeAsync(project.Id, "DRAIN");
        await CreateCostCodeAsync(project.Id, "EARTH");

        var costCodes = await _client.GetFromJsonAsync<List<CostCodeResponse>>($"/projects/{project.Id}/cost-codes");

        Assert.Equal(["DRAIN", "EARTH"], costCodes!.Select(c => c.Code));
    }

    [Fact]
    public async Task Deactivate_marks_the_cost_code_inactive()
    {
        var project = await CreateProjectAsync();
        var costCode = await CreateCostCodeAsync(project.Id, "EARTH");

        var response = await _client.PostAsync($"/cost-codes/{costCode.Id}/deactivate", null);

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<CostCodeResponse>();
        Assert.False(updated?.IsActive);
    }
}