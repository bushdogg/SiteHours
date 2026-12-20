using System.Net;
using SiteHours.IntegrationTests.Infrastructure;

namespace SiteHours.IntegrationTests;

public sealed class HealthEndpointTests(SiteHoursApiFactory factory) : IClassFixture<SiteHoursApiFactory>
{
    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
