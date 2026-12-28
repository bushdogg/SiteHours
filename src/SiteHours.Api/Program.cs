using SiteHours.Api.Features.CostCodes;
using SiteHours.Api.Features.Workers;
using SiteHours.Api.Features.Reports;
using SiteHours.Api.Features.Timesheets;
using SiteHours.Api.ErrorHandling;
using SiteHours.Api.Features.Projects;
using SiteHours.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SiteHours.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SiteHours")
    ?? throw new InvalidOperationException(
        "Connection string 'SiteHours' is not configured. Set ConnectionStrings__SiteHours (see README).");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Locally (Development) and on the demo server (Database:MigrateOnStartup=true), bring the database
// up to date and load the sample data. The seeder skips if data already exists.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SiteHoursDbContext>();
    await db.Database.MigrateAsync();
    await DevelopmentSeeder.SeedAsync(db);
}

app.MapHealthChecks("/health");

// Feature endpoints are mapped here as route groups, e.g. app.MapProjectEndpoints(); (session 1)
app.MapProjectEndpoints();
app.MapCostCodeEndpoints();
app.MapWorkerEndpoints();
app.MapTimesheetEndpoints();
app.MapReportEndpoints();
app.Run();

// Exposes Program to WebApplicationFactory in the integration tests.
public partial class Program;
