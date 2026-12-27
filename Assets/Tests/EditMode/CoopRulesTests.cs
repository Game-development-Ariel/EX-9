using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Tests of the rules for two hostages: digging alone and together, hearing a knock, the hope of being close,
/// the cell check and the fall of the fresh meters.
/// </summary>
public class CoopRulesTests
{
    private const float SecondsTogether = 6f;
    private const float TimesLongerAlone = 3f;
    private const float SecondsAlone = 18f;
    private const float KnockRange = 12f;
    private const float CloseDistance = 3f;
    private const float HopePerMinuteClose = 2f;
    private const float HalfMinute = 30f;
    private const float FrameSeconds = 0.5f;
    private const float Tolerance = 0.0001f;
    private const int PrayerGainAlone = 10;
    private const int TimesMoreTogether = 2;
    private const int PrayerGainTogether = 20;

    private static readonly Vector3 Here = Vector3.zero;

    [Test]
    public void TwoAtTheEarthDigAMeterInTheShortTime()
    {
        Assert.AreEqual(SecondsTogether, CoopRules.DigSeconds(SecondsTogether, 2, TimesLongerAlone), Tolerance);
    }

    [Test]
    public void OneAloneNeedsLonger()
    {
        Assert.AreEqual(SecondsAlone, CoopRules.DigSeconds(SecondsTogether, 1, TimesLongerAlone), Tolerance);
    }

    [Test]
    public void AKnockIsHeardInsideItsRange()
    {
        Assert.IsTrue(CoopRules.HearsKnock(Here, new Vector3(KnockRange, 0f, 0f), KnockRange));
    }

    [Test]
    public void AKnockIsNotHeardFromTooFar()
    {
        Assert.IsFalse(CoopRules.HearsKnock(Here, new Vector3(KnockRange + 1f, 0f, 0f), KnockRange));
    }

    [Test]
    public void TheTimeCloseGrowsOnlyWhileTheyAreClose()
    {
        Assert.AreEqual(HalfMinute + FrameSeconds, CoopRules.NextSecondsClose(HalfMinute, true, FrameSeconds), Tolerance);
        Assert.AreEqual(HalfMinute, CoopRules.NextSecondsClose(HalfMinute, false, FrameSeconds), Tolerance);
    }

    [Test]
    public void TwoCloseOnesAreClose()
    {
        Assert.IsTrue(CoopRules.AreClose(Here, new Vector3(0f, 0f, CloseDistance), CloseDistance));
        Assert.IsFalse(CoopRules.AreClose(Here, new Vector3(0f, 0f, CloseDistance + 1f), CloseDistance));
    }

    [Test]
    public void HalfAMinuteCloseGivesHalfOfTheHopeOfAMinute()
    {
        Assert.AreEqual(1, CoopRules.HopeForBeingClose(HalfMinute, HopePerMinuteClose));
    }

    [Test]
    public void APointOfHopeIsPaidWithItsSeconds()
    {
        Assert.AreEqual(HalfMinute, CoopRules.SecondsPaidFor(1, HopePerMinuteClose), Tolerance);
    }

    [Test]
    public void ACheckPassesOnlyWhenBothAreInPlace()
    {
        Assert.IsTrue(CoopRules.CellCheckPasses(new[] { true, true }));
        Assert.IsFalse(CoopRules.CellCheckPasses(new[] { true, false }));
    }

    [Test]
    public void TheMetersFallOnlyWhenTheOneInTheTunnelIsCaught()
    {
        Assert.IsTrue(CoopRules.FreshMetersFallIn(true));
        Assert.IsFalse(CoopRules.FreshMetersFallIn(false));
    }

    [Test]
    public void APrayerTogetherGivesMore()
    {
        Assert.AreEqual(PrayerGainAlone, CoopRules.PrayerGain(PrayerGainAlone, false, TimesMoreTogether));
        Assert.AreEqual(PrayerGainTogether, CoopRules.PrayerGain(PrayerGainAlone, true, TimesMoreTogether));
    }
}
