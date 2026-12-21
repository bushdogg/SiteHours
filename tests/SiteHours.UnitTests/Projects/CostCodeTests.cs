using SiteHours.Domain.Projects;

namespace SiteHours.UnitTests.Projects;

public class CostCodeTests
{
    [Fact]
    public void New_cost_code_is_active_and_accepts_timesheet_entries()
    {
        var costCode = new CostCode(1, "DEMO-STRUCT", "Structural demolition");

        Assert.True(costCode.IsActive);
        Assert.True(costCode.AcceptsTimesheetEntries);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Code_is_required(string code)
    {
        Assert.Throws<ArgumentException>(() => new CostCode(1, code, "Description"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Project_id_must_be_positive(int projectId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CostCode(projectId, "CODE", "Description"));
    }

    [Fact]
    public void Deactivated_cost_code_does_not_accept_timesheet_entries()
    {
        var costCode = new CostCode(1, "DEMO-STRUCT", "Structural demolition");

        costCode.Deactivate();

        Assert.False(costCode.AcceptsTimesheetEntries);
    }

    [Fact]
    public void Activated_cost_code_does_not_accept_timesheet_entries()
    {
        var costCode = new CostCode(1, "DEMO-STRUCT", "Structural demolition");

        costCode.Activate();

        Assert.True(costCode.AcceptsTimesheetEntries);
    }

}