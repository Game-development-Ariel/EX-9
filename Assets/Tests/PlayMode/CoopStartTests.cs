using System.Collections;
using Fusion;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Tests of how the game for two starts: a level that was chosen "with a friend" gets the object that connects the players,
/// and a level that is played alone doesn't. The room itself needs the internet and a second player, so it is not tested here.
/// </summary>
public class CoopStartTests : DayTests
{
    private const float HalfSecond = 0.5f;
    // The hostage follows the hero a moment later, so they are never at exactly the same place. In meters.
    private const float CloseEnough = 0.5f;
    private const int TwoMeters = 2;

    [TearDown]
    public void PlayAloneAgain()
    {
        CoopChoice.IsOn = false;
        CoopChoice.IsOffline = false;
        CoopChoice.StartsAtOnce = false;
        LogAssert.ignoreFailingMessages = false;
    }

    /// <summary>Opens the last night for two in a room that only this computer knows, and waits until the hostage is in it.</summary>
    private IEnumerator WakeUpInARoomOfMyOwn()
    {
        CoopChoice.IsOn = true;
        // These tests are about the night itself, and not about the waiting room before it.
        CoopChoice.StartsAtOnce = true;
        CoopChoice.IsOffline = true;
        yield return WakeUpIn(GameFiles.Hard);
        float limit = Time.time + WakeUpLimitSeconds;
        yield return new WaitUntil(() => (HostageAvatar.Mine != null && Team.Other != null) || Time.time > limit);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator InARoomThePlayerGetsHisHostageAndTheSharedDay()
    {
        yield return WakeUpInARoomOfMyOwn();

        Assert.IsNotNull(HostageAvatar.Mine, "The player's own hostage was made.");
        Assert.IsNull(HostageAvatar.Other, "Nobody else is in the room.");
        Assert.IsNotNull(Team.Other, "The guards know about the game for two.");
        Assert.IsFalse(Team.Other.GuardsThinkElsewhere, "The first player in the room is where the guards think.");
        Assert.IsTrue(Team.Guards[0].enabled);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheHostageFollowsTheHero()
    {
        yield return WakeUpInARoomOfMyOwn();
        Transform hero = Object.FindAnyObjectByType<FirstPersonMovement>().transform;
        yield return new WaitForSeconds(HalfSecond);

        Assert.Less(Vector3.Distance(hero.position, HostageAvatar.Mine.transform.position), CloseEnough);
        Assert.IsTrue(HostageAvatar.Mine.IsInCell, "He wakes up in his cell.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverDigsAloneDigsSlower()
    {
        yield return WakeUpInARoomOfMyOwn();
        yield return new WaitForSeconds(HalfSecond);

        Assert.Greater(Object.FindAnyObjectByType<DigSite>().WorkTimes, 1f);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheEarthFollowsTheMetersOfTheOtherHostage()
    {
        yield return WakeUpInARoomOfMyOwn();
        DigSite site = Object.FindAnyObjectByType<DigSite>();
        site.Open();

        site.FollowMeters(TwoMeters);
        Assert.AreEqual(TwoMeters, site.MetersDug);
        Assert.AreEqual(0, site.FreshMeters, "The meters of the other hostage are not this one's fresh meters.");

        site.FollowMeters(1);
        Assert.AreEqual(1, site.MetersDug);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheLastPrayerIsSaidOnceForTwo()
    {
        yield return WakeUpIn(GameFiles.Hard);
        Hope hope = Object.FindAnyObjectByType<Hope>();
        LastPrayer prayer = Object.FindAnyObjectByType<LastPrayer>();
        VerseSight verses = Object.FindAnyObjectByType<VerseSight>();
        prayer.IsSaidElsewhere = true;

        hope.Lose(hope.Current);
        yield return null;
        yield return null;
        Assert.AreEqual(0, hope.Current, "The hope of the verse comes from the other computer, and not from both.");
        Assert.IsFalse(verses.IsShowing);

        prayer.FollowVerse();
        Assert.IsTrue(verses.IsShowing, "The verse is shown to both.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhenTheRoomIsLostThePlayerGoesOnAlone()
    {
        yield return WakeUpInARoomOfMyOwn();
        CoopGame game = Object.FindAnyObjectByType<CoopGame>();
        yield return Object.FindAnyObjectByType<NetworkRunner>().Shutdown();
        float limit = Time.time + WakeUpLimitSeconds;
        yield return new WaitUntil(() => (!game.IsConnected && Team.Other == null) || Time.time > limit);
        yield return null;

        Assert.IsNull(Team.Other, "The guards know that nobody else plays.");
        Assert.AreEqual(0, game.PlayersNow);
        Assert.IsTrue(Team.Guards[0].enabled);
        Assert.AreEqual(1f, Object.FindAnyObjectByType<DigSite>().WorkTimes, "Alone he digs as in the game for one.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheLastNightForTwoCanBePlayedToItsEndByOne()
    {
        yield return WakeUpInARoomOfMyOwn();
        BlindEveryone();
        Object.FindAnyObjectByType<CellRounds>().enabled = false;
        // The bot digs without its lamp, which is slow already, and the test is about the end of the night and not about the speed.
        Object.FindAnyObjectByType<SharedTunnel>().TimesLongerAlone = 1f;

        yield return PlayToTheEnd();
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator ALevelForTwoLooksForTheOtherHostage()
    {
        CoopChoice.IsOn = true;
        // These tests are about the night itself, and not about the waiting room before it.
        CoopChoice.StartsAtOnce = true;
        // Without the internet Fusion writes errors of its own. The level must go on alone all the same.
        LogAssert.ignoreFailingMessages = true;
        yield return WakeUpIn(GameFiles.Hard);

        CoopGame game = Object.FindAnyObjectByType<CoopGame>();
        Assert.IsNotNull(game);
        // The answer of the room comes later, and its errors belong to this test and not to the next one.
        yield return new WaitUntil(() => !game.IsLooking);
        Assert.IsNotNull(Object.FindAnyObjectByType<FirstPersonMovement>(), "The hero is there, with or without a room.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator ALevelPlayedAloneHasNoGameForTwo()
    {
        CoopChoice.IsOn = false;
        yield return WakeUpIn(GameFiles.Hard);

        Assert.IsNull(Object.FindAnyObjectByType<CoopGame>());
    }
}
