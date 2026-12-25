using SiteHours.Domain.Common;
using SiteHours.Domain.Projects;

namespace SiteHours.UnitTests.Projects;

public class ProjectTests
{
    private static Project NewProject() =>
        new("P-1042", "Port Road demolition", "Fictional Council", new DateOnly(2027, 1, 4));

    [Fact]
    public void New_project_starts_planned_and_does_not_accept_hours()
    {
        var project = NewProject();

        Assert.Equal(ProjectStatus.Planned, project.Status);
        Assert.False(project.AcceptsTimesheetEntries);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Code_is_required(string code)
    {
        Assert.Throws<ArgumentException>(() =>
            new Project(code, "Name", "Client", new DateOnly(2027, 1, 4)));
    }

    [Fact]
    public void End_date_cannot_be_before_start_date()
    {
        Assert.Throws<ArgumentException>(() =>
            new Project("P-1", "Name", "Client", new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 3)));
    }

    [Fact]
    public void Closed_project_cannot_be_reactivated()
    {
        var project = NewProject();
        project.Activate();
        project.Close();

        var ex = Assert.Throws<DomainException>(project.Activate);
        Assert.Contains("closed", ex.Message);
    }
}