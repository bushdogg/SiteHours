using System.Net.Http.Json;
using SiteHours.Api.Features.CostCodes;
using SiteHours.Api.Features.Projects;
using SiteHours.Api.Features.Workers;

namespace SiteHours.IntegrationTests.Infrastructure;

/// <summary>Creates the records a test needs through the real API.</summary>
public sealed class ApiTestData(HttpClient client)
{
    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..12];

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task<ProjectResponse> ProjectAsync(bool active = true)
    {
        var project = await ReadAsync<ProjectResponse>(await client.PostAsJsonAsync("/projects",
            new CreateProjectRequest(Unique("P"), "Test project", "Test client", new DateOnly(2027, 1, 4))));

        return active
            ? await ReadAsync<ProjectResponse>(await client.PostAsync($"/projects/{project.Id}/activate", null))
            : project;
    }

    public async Task<CostCodeResponse> CostCodeAsync(int projectId) =>
        await ReadAsync<CostCodeResponse>(await client.PostAsJsonAsync(
            $"/projects/{projectId}/cost-codes", new CreateCostCodeRequest("EARTH", "Earthworks")));

    public async Task<WorkerResponse> WorkerAsync(string role = "Operator", decimal rate = 50.00m, int? supervisorId = null) =>
        await ReadAsync<WorkerResponse>(await client.PostAsJsonAsync(
            "/workers", new CreateWorkerRequest(Unique("E"), "Test Worker", role, rate, supervisorId)));
}