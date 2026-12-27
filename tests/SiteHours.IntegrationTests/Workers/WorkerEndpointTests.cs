using System.Net;
using System.Net.Http.Json;
using SiteHours.Api.Features.Workers;
using SiteHours.IntegrationTests.Infrastructure;

namespace SiteHours.IntegrationTests.Workers;

[Collection(ApiCollection.Name)]
public sealed class WorkerEndpointTests(SiteHoursApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    // Tests share one database, so each worker gets a unique employee number.
    private static string UniqueEmployeeNumber() => $"E-{Guid.NewGuid():N}"[..12];

    private static CreateWorkerRequest NewWorker(string role = "Operator", decimal rate = 52.50m, int? supervisorId = null) =>
        new(UniqueEmployeeNumber(), "Test Worker", role, rate, supervisorId);

    private async Task<WorkerResponse> CreateWorkerAsync(CreateWorkerRequest request)
    {
        var response = await _client.PostAsJsonAsync("/workers", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<WorkerResponse>())!;
    }

    [Fact]
    public async Task Create_returns_201_with_the_worker()
    {
        var request = NewWorker();

        var response = await _client.PostAsJsonAsync("/workers", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var worker = await response.Content.ReadFromJsonAsync<WorkerResponse>();
        Assert.Equal(request.EmployeeNumber, worker?.EmployeeNumber);
        Assert.Equal("Operator", worker?.Role);
        Assert.Equal(52.50m, worker?.HourlyRate);
        Assert.True(worker?.IsActive);
    }

    [Fact]
    public async Task Create_with_unknown_role_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/workers", NewWorker(role: "Astronaut"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_with_missing_supervisor_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/workers", NewWorker(supervisorId: 999999));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_with_existing_supervisor_returns_201()
    {
        var supervisor = await CreateWorkerAsync(NewWorker(role: "Supervisor", rate: 78.00m));

        var worker = await CreateWorkerAsync(NewWorker(supervisorId: supervisor.Id));

        Assert.Equal(supervisor.Id, worker.SupervisorId);
    }

    [Fact]
    public async Task Duplicate_employee_number_returns_409()
    {
        var request = NewWorker();
        await CreateWorkerAsync(request);

        var response = await _client.PostAsJsonAsync("/workers", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Get_unknown_worker_returns_404()
    {
        var response = await _client.GetAsync("/workers/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRate_updates_the_rate()
    {
        var worker = await CreateWorkerAsync(NewWorker());

        var response = await _client.PutAsJsonAsync($"/workers/{worker.Id}/rate", new ChangeRateRequest(60.00m));

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<WorkerResponse>();
        Assert.Equal(60.00m, updated?.HourlyRate);
    }

    [Fact]
    public async Task ChangeRate_to_zero_returns_400()
    {
        var worker = await CreateWorkerAsync(NewWorker());

        var response = await _client.PutAsJsonAsync($"/workers/{worker.Id}/rate", new ChangeRateRequest(0m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}