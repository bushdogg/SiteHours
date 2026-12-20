using SiteHours.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SiteHours")
    ?? throw new InvalidOperationException(
        "Connection string 'SiteHours' is not configured. Set ConnectionStrings__SiteHours (see README).");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

// Feature endpoints are mapped here as route groups, e.g. app.MapProjectEndpoints(); (session 1)

app.Run();

// Exposes Program to WebApplicationFactory in the integration tests.
public partial class Program;
