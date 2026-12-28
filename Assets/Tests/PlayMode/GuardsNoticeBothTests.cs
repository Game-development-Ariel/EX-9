using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Tests that the guards notice the second hostage exactly as they notice the hero, in the real scene of the last night and with no network.
/// Half of them are the computer where the guards think: a guard who was told about the second hostage comes, and takes him and not the hero.
/// The other half are the computer that only shows the guards: what they notice there is told, and nothing happens to them there.
/// </summary>
public class GuardsNoticeBothTests : DayTests
{
    // A guard's run across the level.
    private const float RunLimitSeconds = 120f;
    // Longer than a guard needs to understand what he sees or hears, in seconds.
    private const float WorkSeconds = 6f;
    // So little work in a frame that the stones don't finish in the middle of a test, in seconds.
    private const float TouchSeconds = 0.0001f;
    private const float AnyWorry = 0.01f;
    // Every guard lies down sooner or later. This is enough time for one of them, in seconds.
    private const float SleepLimitSeconds = 600f;

    private FakeSecondHostage other;
    private WallWatch wall;
    private TunnelWatch tunnel;
    private GuardBrain guard;

    private IEnumerator WakeUpWithSecondHostage(bool guardsThinkHere)
    {
        yield return WakeUpIn(GameFiles.Hard);
        // The checks of the cell would send guards around by themselves.
        Object.FindAnyObjectByType<CellRounds>().enabled = false;
        wall = Object.FindAnyObjectByType<WallWatch>();
        tunnel = Object.FindAnyObjectByType<TunnelWatch>();
        guard = Team.Guards[0];
        other = new FakeSecondHostage { Place = Team.HeroPlace, IsInCell = true, GuardsThinkElsewhere = !guardsThinkHere };
        Team.Other = other;
        if (!guardsThinkHere)
        {
            OnlyShowTheGuards();
        }
    }

    /// <summary>The guards think on the other computer from now on, and there they are awake and on their feet.</summary>
    private void OnlyShowTheGuards()
    {
        other.GuardsThinkElsewhere = true;
        foreach (GuardBrain one in Team.Guards)
        {
            one.enabled = false;
            one.ShowFromFar(false, false, false);
        }
    }

    private static IEnumerator WaitFor(System.Func<bool> happened)
    {
        float limit = Time.time + RunLimitSeconds;
        yield return new WaitUntil(() => happened() || Time.time > limit);
    }

    private IEnumerator MoveStones()
    {
        for (float worked = 0f; worked < WorkSeconds; worked += Time.deltaTime)
        {
            Walker.Way.StonesToMove.Hold(TouchSeconds);
            yield return null;
        }
        Walker.Way.StonesToMove.Release();
    }

    // ---------------------------------------------------------------- the computer where the guards think

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverStillMovesStonesWhenTheGuardComesIsTheOneHeTakes()
    {
        yield return WakeUpWithSecondHostage(true);
        other.IsMovingStones = true;

        wall.RunToTheOther(guard);
        Assert.IsNotNull(other.Thought, "He is told that a guard heard him.");
        yield return WaitFor(() => other.TimesCaught > 0);

        Assert.AreEqual(1, other.TimesCaught);
        StringAssert.Contains(guard.Character.name, other.CaughtBecause);
        Assert.AreEqual(0, Catches, "The hero did nothing.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverStopsInTimeIsNotTaken()
    {
        yield return WakeUpWithSecondHostage(true);

        wall.RunToTheOther(guard);
        string first = other.Thought;
        yield return WaitFor(() => other.Thought != first);

        Assert.AreNotEqual(first, other.Thought, "He is told that the guard found nothing.");
        Assert.AreEqual(0, other.TimesCaught);
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverIsNoticedInTheTunnelIsTheOneHeTakes()
    {
        yield return WakeUpWithSecondHostage(true);
        other.IsInCell = false;
        other.IsBehindTheWall = true;
        other.IsNoticedInTheTunnel = true;

        tunnel.RunToTheOther(guard);
        yield return WaitFor(() => other.TimesCaught > 0);

        Assert.AreEqual(1, other.TimesCaught);
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoSawTheOtherAtTheWallRunsAtHim()
    {
        yield return WakeUpWithSecondHostage(true);

        Team.OtherWasSeenAtTheWall(guard);
        Assert.IsTrue(Team.ChasesTheOther(guard));
        yield return WaitFor(() => other.TimesCaught > 0);

        Assert.AreEqual(1, other.TimesCaught, "He is in the cell, and that doesn't help him.");
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoHeardStepsGoesToLook()
    {
        yield return WakeUpWithSecondHostage(true);
        yield return WaitFor(() => guard.IsInRoutine && !guard.IsAsleep && !guard.HasErrand);

        guard.LookFor(other.Place, false);

        Assert.IsTrue(guard.IsSearching);
        Assert.Greater(guard.Worry, AnyWorry);
    }

    // ---------------------------------------------------------------- the computer that only shows the guards

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator StonesThatAreHeardHereAreToldToTheOtherComputer()
    {
        yield return WakeUpWithSecondHostage(false);
        // On the other side of the stones: he hears them, and sees nothing.
        guard.transform.position = Layout.TileCenter(Layout.FindAll(LevelLayout.ShaftFloor)[0]);

        yield return MoveStones();

        CollectionAssert.Contains(other.Clues, GuardClue.StonesInTheWall);
        CollectionAssert.Contains(other.Clues, GuardClue.FarNoise, "Long work is heard far away too.");
        Assert.IsFalse(guard.HasErrand, "Here he is only shown.");
        Assert.IsFalse(guard.IsSearching);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoSeesTheWorkHereTellsTheOtherComputer()
    {
        yield return WakeUpWithSecondHostage(false);
        guard.transform.position = Team.HeroPlace;

        yield return MoveStones();

        CollectionAssert.Contains(other.Clues, GuardClue.SeesWorkAtTheWall);
        Assert.IsFalse(guard.IsChasing, "Here he is only shown.");
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoSleepsOnTheOtherComputerSeesNothingHere()
    {
        yield return WakeUpWithSecondHostage(false);
        foreach (GuardBrain one in Team.Guards)
        {
            one.ShowFromFar(true, true, false);
        }
        guard.transform.position = Team.HeroPlace;

        yield return MoveStones();

        CollectionAssert.DoesNotContain(other.Clues, GuardClue.SeesWorkAtTheWall);
        CollectionAssert.DoesNotContain(other.Clues, GuardClue.StonesInTheWall);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoSleptWhenTheTwoMetStillNoticesLater()
    {
        yield return WakeUpWithSecondHostage(true);
        float limit = Time.time + SleepLimitSeconds;
        GuardBrain sleeper = null;
        while (sleeper == null && Time.time < limit)
        {
            sleeper = System.Linq.Enumerable.FirstOrDefault(Team.Guards, one => one.IsAsleep);
            yield return null;
        }
        Assert.IsNotNull(sleeper, "Somebody fell asleep.");

        OnlyShowTheGuards();
        Assert.IsFalse(sleeper.IsAsleep, "On the computer where he thinks he is awake, and only that counts.");
        Assert.IsFalse(sleeper.IsResting);
        sleeper.transform.position = Team.HeroPlace;
        yield return MoveStones();

        CollectionAssert.Contains(other.Clues, GuardClue.SeesWorkAtTheWall);
    }
}
