using System.Net;
using System.Net.Http.Json;
using SiteHours.Api.Features.CostCodes;
using SiteHours.Api.Features.Reports;
using SiteHours.Api.Features.Timesheets;
using SiteHours.Api.Features.Workers;
using SiteHours.IntegrationTests.Infrastructure;

namespace SiteHours.IntegrationTests.Timesheets;

[Collection(ApiCollection.Name)]
public sealed class TimesheetEndpointTests(SiteHoursApiFactory factory)
{
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private readonly HttpClient _client = factory.CreateClient();
    private ApiTestData Data => new(_client);

    // A worker with a supervisor, plus an active project and cost code to book hours to.
    private async Task<(WorkerResponse Supervisor, WorkerResponse Worker, CostCodeResponse CostCode)> SetUpAsync()
    {
        var supervisor = await Data.WorkerAsync(role: "Supervisor", rate: 78.00m);
        var worker = await Data.WorkerAsync(rate: 50.00m, supervisorId: supervisor.Id);
        var project = await Data.ProjectAsync();
        var costCode = await Data.CostCodeAsync(project.Id);
        return (supervisor, worker, costCode);
    }

    private async Task<TimesheetResponse> CreateTimesheetAsync(int workerId) =>
        await ApiTestData.ReadAsync<TimesheetResponse>(
            await _client.PostAsJsonAsync("/timesheets", new CreateTimesheetRequest(workerId, Monday)));

    private async Task<TimesheetResponse> AddLineAsync(int timesheetId, int costCodeId, DateOnly date, decimal hours) =>
        await ApiTestData.ReadAsync<TimesheetResponse>(
            await _client.PostAsJsonAsync($"/timesheets/{timesheetId}/lines", new AddLineRequest(costCodeId, date, hours)));

    private async Task<TimesheetResponse> SubmittedTimesheetAsync(int workerId, int costCodeId)
    {
        var timesheet = await CreateTimesheetAsync(workerId);
        await AddLineAsync(timesheet.Id, costCodeId, Monday, 8m);
        return await ApiTestData.ReadAsync<TimesheetResponse>(
            await _client.PostAsync($"/timesheets/{timesheet.Id}/submit", null));
    }

    private Task<HttpResponseMessage> ApproveAsync(int timesheetId, int approverId) =>
        _client.PostAsJsonAsync($"/timesheets/{timesheetId}/approve", new ApproveTimesheetRequest(approverId));

    [Fact]
    public async Task Create_returns_201_with_a_draft_timesheet()
    {
        var (_, worker, _) = await SetUpAsync();

        var response = await _client.PostAsJsonAsync("/timesheets", new CreateTimesheetRequest(worker.Id, Monday));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var timesheet = await response.Content.ReadFromJsonAsync<TimesheetResponse>();
        Assert.Equal("Draft", timesheet?.Status);
        Assert.Empty(timesheet!.Lines);
    }

    [Fact]
    public async Task R1_second_timesheet_for_the_same_week_returns_409()
    {
        var (_, worker, _) = await SetUpAsync();
        await CreateTimesheetAsync(worker.Id);

        var response = await _client.PostAsJsonAsync("/timesheets", new CreateTimesheetRequest(worker.Id, Monday));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_for_missing_worker_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/timesheets", new CreateTimesheetRequest(999999, Monday));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task R4_more_than_24_hours_in_a_day_returns_409()
    {
        var (_, worker, costCode) = await SetUpAsync();
        var timesheet = await CreateTimesheetAsync(worker.Id);
        await AddLineAsync(timesheet.Id, costCode.Id, Monday, 20m);

        var response = await _client.PostAsJsonAsync(
            $"/timesheets/{timesheet.Id}/lines", new AddLineRequest(costCode.Id, Monday, 5m));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task R5_hours_on_an_inactive_project_return_409()
    {
        var (_, worker, _) = await SetUpAsync();
        var plannedProject = await Data.ProjectAsync(active: false);
        var costCode = await Data.CostCodeAsync(plannedProject.Id);
        var timesheet = await CreateTimesheetAsync(worker.Id);

        var response = await _client.PostAsJsonAsync(
            $"/timesheets/{timesheet.Id}/lines", new AddLineRequest(costCode.Id, Monday, 8m));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Remove_line_takes_it_off_the_timesheet()
    {
        var (_, worker, costCode) = await SetUpAsync();
        var timesheet = await CreateTimesheetAsync(worker.Id);
        var withLine = await AddLineAsync(timesheet.Id, costCode.Id, Monday, 8m);

        var response = await _client.DeleteAsync($"/timesheets/{timesheet.Id}/lines/{withLine.Lines[0].Id}");

        var updated = await ApiTestData.ReadAsync<TimesheetResponse>(response);
        Assert.Empty(updated.Lines);
    }

    [Fact]
    public async Task R9_approval_by_someone_other_than_the_supervisor_returns_409()
    {
        var (_, worker, costCode) = await SetUpAsync();
        var timesheet = await SubmittedTimesheetAsync(worker.Id, costCode.Id);
        var someoneElse = await Data.WorkerAsync(role: "Supervisor");

        var response = await ApproveAsync(timesheet.Id, someoneElse.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task R10_rejection_without_a_reason_returns_400()
    {
        var (supervisor, worker, costCode) = await SetUpAsync();
        var timesheet = await SubmittedTimesheetAsync(worker.Id, costCode.Id);

        var response = await _client.PostAsJsonAsync(
            $"/timesheets/{timesheet.Id}/reject", new RejectTimesheetRequest(supervisor.Id, ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task R11_approval_snapshots_the_rate_so_a_later_pay_rise_does_not_change_cost()
    {
        var (supervisor, worker, costCode) = await SetUpAsync();          // worker on $50/hour
        var timesheet = await SubmittedTimesheetAsync(worker.Id, costCode.Id); // 8 hours

        await ApiTestData.ReadAsync<TimesheetResponse>(await ApproveAsync(timesheet.Id, supervisor.Id));
        await _client.PutAsJsonAsync($"/workers/{worker.Id}/rate", new ChangeRateRequest(60.00m));

        var approved = await _client.GetFromJsonAsync<TimesheetResponse>($"/timesheets/{timesheet.Id}");
        Assert.Equal("Approved", approved?.Status);
        var line = Assert.Single(approved!.Lines);
        Assert.Equal(50.00m, line.RateAtApproval);
        Assert.Equal(400.00m, line.Cost);
    }

    [Fact]
    public async Task Labour_cost_report_counts_only_approved_hours()
    {
        var (supervisor, worker, costCode) = await SetUpAsync();
        var otherWorker = await Data.WorkerAsync(rate: 50.00m, supervisorId: supervisor.Id);

        var approved = await SubmittedTimesheetAsync(worker.Id, costCode.Id);      // 8 hours, approved below
        await SubmittedTimesheetAsync(otherWorker.Id, costCode.Id);                 // 8 hours, left submitted
        await ApiTestData.ReadAsync<TimesheetResponse>(await ApproveAsync(approved.Id, supervisor.Id));

        var report = await _client.GetFromJsonAsync<List<LabourCostRow>>(
            $"/reports/labour-cost?projectId={costCode.ProjectId}");

        var row = Assert.Single(report!);
        Assert.Equal(8m, row.Hours);
        Assert.Equal(400.00m, row.Cost);
    }
}