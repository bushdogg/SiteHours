using SiteHours.Domain.Workers;

namespace SiteHours.UnitTests.Workers;

public class WorkerTests
{
    private static Worker NewWorker() =>
        new("E1001", "Sam Taylor", WorkerRole.Operator, 52.50m);

    [Fact]
    public void New_worker_is_active_with_the_given_rate()
    {
        var worker = NewWorker();

        Assert.True(worker.IsActive);
        Assert.Equal(52.50m, worker.HourlyRate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Employee_number_is_required(string employeeNumber)
    {
        Assert.Throws<ArgumentException>(() =>
            new Worker(employeeNumber, "Sam Taylor", WorkerRole.Operator, 52.50m));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-10.0)]
    public void Hourly_rate_must_be_positive(double rate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Worker("E1001", "Sam Taylor", WorkerRole.Operator, (decimal)rate));
    }

    [Fact]
    public void ChangeRate_updates_the_rate()
    {
        var worker = NewWorker();

        worker.ChangeRate(60.00m);

        Assert.Equal(60.00m, worker.HourlyRate);
    }

    [Fact]
    public void ChangeRate_rejects_invalid_rate_and_keeps_the_old_one()
    {
        var worker = NewWorker();

        Assert.Throws<ArgumentOutOfRangeException>(() => worker.ChangeRate(-5m));

        Assert.Equal(52.50m, worker.HourlyRate);
    }

    [Fact]
    public void Supervisor_id_of_zero_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Worker("E1001", "Sam Taylor", WorkerRole.Operator, 52.50m, supervisorId: 0));
    }

    [Fact]
    public void Worker_without_a_supervisor_is_allowed()
    {
        var worker = new Worker("E1001", "Sam Taylor", WorkerRole.Supervisor, 75.00m, supervisorId: null);

        Assert.Null(worker.SupervisorId);
    }
}