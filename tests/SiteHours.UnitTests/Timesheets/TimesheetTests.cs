using SiteHours.Domain.Common;
using SiteHours.Domain.Projects;
using SiteHours.Domain.Timesheets;
using SiteHours.Domain.Workers;

namespace SiteHours.UnitTests.Timesheets;

public class TimesheetTests
{
    private const int WorkerId = 3;
    private const int SupervisorId = 7;
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateTimeOffset Now = new(2027, 1, 8, 17, 0, 0, TimeSpan.FromHours(10.5));

    private static Project ActiveProject()
    {
        var project = new Project("P-1042", "Port Road demolition", "Fictional Council", Monday);
        project.Activate();
        return project;
    }

    private static CostCode ActiveCostCode() => new(1, "DEMO-STRUCT", "Structural demolition");

    private static Worker WorkerWithSupervisor() =>
        new("E1001", "Sam Taylor", WorkerRole.Operator, 50.00m, supervisorId: SupervisorId);

    private static Timesheet DraftWithOneDay()
    {
        var timesheet = new Timesheet(WorkerId, Monday);
        timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday, 8m);
        return timesheet;
    }

    private static Timesheet Submitted()
    {
        var timesheet = DraftWithOneDay();
        timesheet.Submit(Now);
        return timesheet;
    }

    [Fact]
    public void R2_week_must_start_on_a_monday()
    {
        Assert.Throws<ArgumentException>(() => new Timesheet(WorkerId, Monday.AddDays(1)));
    }

    [Fact]
    public void R2_line_must_fall_within_the_week()
    {
        var timesheet = new Timesheet(WorkerId, Monday);

        Assert.Throws<ArgumentException>(() =>
            timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday.AddDays(7), 8m));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(1.1)]
    public void R3_hours_must_be_positive_quarter_hours(double hours)
    {
        var timesheet = new Timesheet(WorkerId, Monday);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday, (decimal)hours));
    }

    [Fact]
    public void R4_rejects_more_than_24_hours_in_a_day()
    {
        var timesheet = DraftWithOneDay();                                  // 8 hours on Monday
        timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday, 16m);  // 24 hours: allowed

        Assert.Throws<DomainException>(() =>
            timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday, 0.25m));
    }

    [Fact]
    public void R5_rejects_hours_on_an_inactive_project()
    {
        var timesheet = new Timesheet(WorkerId, Monday);
        var plannedProject = new Project("P-2000", "Not started", "Fictional Council", Monday);

        Assert.Throws<DomainException>(() =>
            timesheet.AddLine(plannedProject, ActiveCostCode(), Monday, 8m));
    }

    [Fact]
    public void R5_rejects_hours_on_an_inactive_cost_code()
    {
        var timesheet = new Timesheet(WorkerId, Monday);
        var costCode = ActiveCostCode();
        costCode.Deactivate();

        Assert.Throws<DomainException>(() =>
            timesheet.AddLine(ActiveProject(), costCode, Monday, 8m));
    }

    [Fact]
    public void R6_submitted_timesheet_cannot_be_edited()
    {
        var timesheet = Submitted();

        Assert.Throws<DomainException>(() =>
            timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday.AddDays(1), 8m));
    }

    [Fact]
    public void R6_editing_a_rejected_timesheet_returns_it_to_draft()
    {
        var timesheet = Submitted();
        timesheet.Reject(WorkerWithSupervisor(), SupervisorId, "Wrong cost code on Monday", Now);

        timesheet.AddLine(ActiveProject(), ActiveCostCode(), Monday.AddDays(1), 8m);

        Assert.Equal(TimesheetStatus.Draft, timesheet.Status);
    }

    [Fact]
    public void R7_empty_timesheet_cannot_be_submitted()
    {
        var timesheet = new Timesheet(WorkerId, Monday);

        Assert.Throws<DomainException>(() => timesheet.Submit(Now));
    }

    [Fact]
    public void R8_draft_timesheet_cannot_be_approved()
    {
        var timesheet = DraftWithOneDay();

        Assert.Throws<DomainException>(() =>
            timesheet.Approve(WorkerWithSupervisor(), SupervisorId, Now));
    }

    [Fact]
    public void R8_approved_timesheet_is_final()
    {
        var timesheet = Submitted();
        timesheet.Approve(WorkerWithSupervisor(), SupervisorId, Now);

        Assert.Throws<DomainException>(() =>
            timesheet.Reject(WorkerWithSupervisor(), SupervisorId, "Changed my mind", Now));
    }

    [Fact]
    public void R9_only_the_supervisor_can_approve()
    {
        var timesheet = Submitted();
        const int someoneElse = 99;

        Assert.Throws<DomainException>(() =>
            timesheet.Approve(WorkerWithSupervisor(), someoneElse, Now));
    }

    [Fact]
    public void R9_workers_cannot_approve_their_own_timesheet()
    {
        var timesheet = Submitted();
        var selfSupervised = new Worker("E1001", "Sam Taylor", WorkerRole.Supervisor, 50.00m, supervisorId: WorkerId);

        Assert.Throws<DomainException>(() => timesheet.Approve(selfSupervised, WorkerId, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void R10_rejection_requires_a_reason(string reason)
    {
        var timesheet = Submitted();

        Assert.Throws<ArgumentException>(() =>
            timesheet.Reject(WorkerWithSupervisor(), SupervisorId, reason, Now));
    }

    [Fact]
    public void R11_approval_snapshots_the_rate_so_later_changes_do_not_alter_cost()
    {
        var timesheet = Submitted();                                        // 8 hours
        var worker = WorkerWithSupervisor();                                // $50/hour

        timesheet.Approve(worker, SupervisorId, Now);
        worker.ChangeRate(60.00m);                                          // pay rise after approval

        var line = Assert.Single(timesheet.Lines);
        Assert.Equal(50.00m, line.RateAtApproval);
        Assert.Equal(400.00m, line.Cost);
    }

    [Fact]
    public void Approval_records_who_approved_and_when()
    {
        var timesheet = Submitted();

        timesheet.Approve(WorkerWithSupervisor(), SupervisorId, Now);

        Assert.Equal(TimesheetStatus.Approved, timesheet.Status);
        Assert.Equal(SupervisorId, timesheet.ReviewedById);
        Assert.Equal(Now, timesheet.ReviewedAt);
    }
}