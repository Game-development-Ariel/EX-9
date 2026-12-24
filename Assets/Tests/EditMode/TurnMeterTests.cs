using NUnit.Framework;

/// <summary>Tests of the meter that adds up how much the hero turned.</summary>
public class TurnMeterTests
{
    private const float Tolerance = 0.001f;

    [Test]
    public void StartsAtZero()
    {
        Assert.AreEqual(0f, new TurnMeter().TotalDegrees);
    }

    [Test]
    public void TheFirstAngleIsOnlyTheStartingPoint()
    {
        var meter = new TurnMeter();

        meter.Record(200f);

        Assert.AreEqual(0f, meter.TotalDegrees);
    }

    [Test]
    public void TurningAddsUp()
    {
        var meter = new TurnMeter();
        meter.Record(0f);
        meter.Record(30f);
        meter.Record(70f);

        Assert.AreEqual(70f, meter.TotalDegrees, Tolerance);
    }

    [Test]
    public void TurningBackAddsAndDoesNotCancel()
    {
        var meter = new TurnMeter();
        meter.Record(0f);
        meter.Record(40f);
        meter.Record(0f);

        Assert.AreEqual(80f, meter.TotalDegrees, Tolerance);
    }

    [Test]
    public void PassingThroughZeroCountsTheShortWay()
    {
        var meter = new TurnMeter();
        meter.Record(350f);
        meter.Record(10f);

        Assert.AreEqual(20f, meter.TotalDegrees, Tolerance);
    }
}
