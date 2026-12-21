using Microsoft.EntityFrameworkCore;
using SiteHours.Domain.Projects;
using SiteHours.Domain.Timesheets;
using SiteHours.Domain.Workers;

namespace SiteHours.Infrastructure.Persistence;

/// <summary>Fictional data for local development. Builds everything through the domain, so it obeys every rule.</summary>
public static class DevelopmentSeeder
{
    public static async Task SeedAsync(SiteHoursDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Projects.AnyAsync(cancellationToken))
            return; // already seeded

        // Projects: two active, one still planned (so R5 can be seen in action).
        var civil = new Project("P-1042", "Northern Connector civil works", "Fictional Roads Authority", new DateOnly(2026, 10, 5));
        var demolition = new Project("P-1043", "Port Road warehouse demolition", "Fictional Property Group", new DateOnly(2026, 11, 2));
        var remediation = new Project("P-1044", "Riverside site remediation", "Fictional Water Utility", new DateOnly(2027, 2, 1));
        civil.Activate();
        demolition.Activate();
        db.Projects.AddRange(civil, demolition, remediation);
        await db.SaveChangesAsync(cancellationToken); // SQL Server generates the IDs here

        var earthworks = new CostCode(civil.Id, "CIV-EARTH", "Earthworks");
        var drainage = new CostCode(civil.Id, "CIV-DRAIN", "Drainage");
        var softStrip = new CostCode(demolition.Id, "DEMO-STRIP", "Soft strip");
        var structural = new CostCode(demolition.Id, "DEMO-STRUCT", "Structural demolition");
        var sampling = new CostCode(remediation.Id, "REM-SAMPLE", "Soil sampling");
        db.CostCodes.AddRange(earthworks, drainage, softStrip, structural, sampling);

        var supervisorA = new Worker("E1000", "Alex Morgan", WorkerRole.Supervisor, 78.00m);
        var supervisorB = new Worker("E1001", "Jordan Lee", WorkerRole.Supervisor, 76.50m);
        db.Workers.AddRange(supervisorA, supervisorB);
        await db.SaveChangesAsync(cancellationToken); // supervisors need IDs before crew can reference them

        Worker[] crew =
        [
            new("E1010", "Sam Taylor", WorkerRole.Operator, 58.00m, supervisorA.Id),
            new("E1011", "Chris Nguyen", WorkerRole.Labourer, 45.50m, supervisorA.Id),
            new("E1012", "Pat O'Brien", WorkerRole.Labourer, 45.50m, supervisorA.Id),
            new("E1013", "Riley Singh", WorkerRole.Engineer, 72.00m, supervisorA.Id),
            new("E1020", "Jamie Walker", WorkerRole.Operator, 59.00m, supervisorB.Id),
            new("E1021", "Morgan Davies", WorkerRole.Labourer, 46.00m, supervisorB.Id),
            new("E1022", "Taylor Kim", WorkerRole.Labourer, 46.00m, supervisorB.Id),
            new("E1023", "Casey Brown", WorkerRole.Engineer, 70.00m, supervisorB.Id),
        ];
        db.Workers.AddRange(crew);
        await db.SaveChangesAsync(cancellationToken);

        // Timesheets for the last four weeks, in every status.
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        for (var i = 0; i < crew.Length; i++)
        {
            var worker = crew[i];
            var supervisorId = worker.SupervisorId!.Value;
            var (project, primary, secondary) = i < 4 ? (civil, earthworks, drainage) : (demolition, structural, softStrip);

            var threeWeeksAgo = Week(worker, thisMonday.AddDays(-21), project, primary, secondary);
            threeWeeksAgo.Submit(now);
            threeWeeksAgo.Approve(worker, supervisorId, now);

            var twoWeeksAgo = Week(worker, thisMonday.AddDays(-14), project, primary, secondary);
            twoWeeksAgo.Submit(now);
            if (i % 3 == 0)
                twoWeeksAgo.Reject(worker, supervisorId, "Wednesday's hours look high. Please check the cost code.", now);
            else
                twoWeeksAgo.Approve(worker, supervisorId, now);

            var lastWeek = Week(worker, thisMonday.AddDays(-7), project, primary, secondary);
            lastWeek.Submit(now);

            var thisWeek = new Timesheet(worker.Id, thisMonday);
            thisWeek.AddLine(project, primary, thisMonday, 8m);

            db.Timesheets.AddRange(threeWeeksAgo, twoWeeksAgo, lastWeek, thisWeek);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    // A normal Monday-to-Friday week: 8 hours a day, Wednesday split across two cost codes.
    private static Timesheet Week(Worker worker, DateOnly monday, Project project, CostCode primary, CostCode secondary)
    {
        var timesheet = new Timesheet(worker.Id, monday);
        for (var day = 0; day < 5; day++)
        {
            var date = monday.AddDays(day);
            if (day == 2)
            {
                timesheet.AddLine(project, primary, date, 5.5m);
                timesheet.AddLine(project, secondary, date, 2.5m, "Afternoon on secondary scope");
            }
            else
            {
                timesheet.AddLine(project, primary, date, 8m);
            }
        }
        return timesheet;
    }
}