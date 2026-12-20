using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteHours.Infrastructure.Persistence;

namespace SiteHours.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SiteHoursDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
