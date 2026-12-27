using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Tests of the guards with a second hostage, in the real scene of the last night and with no network:
/// a guard who saw the second hostage runs to him and catches him and not the hero, and a check of the cell
/// that finds only one of the two sends the guard after the one who is missing.
/// </summary>
public class CoopGuardsTests : DayTests
{
    // A guard's run across the level to the second hostage.
    private const float ChaseLimitSeconds = 120f;

    private FakeSecondHostage other;

    /// <summary>The second hostage stands where a guard stands at the start of the night: a place the guards can get to.</summary>
    private IEnumerator WakeUpWithSecondHostage()
    {
        yield return WakeUpIn(GameFiles.Hard);
        // The checks of the cell would send guards around by themselves, and these tests send them.
        Object.FindAnyObjectByType<CellRounds>().enabled = false;
        other = new FakeSecondHostage { Place = Team.Guards[Team.Guards.Count - 1].transform.position };
        Team.Other = other;
    }

    private IEnumerator WaitUntilTheOtherIsCaught()
    {
        float limit = Time.time + ChaseLimitSeconds;
        yield return new WaitUntil(() => other.CaughtBecause != null || Time.time > limit);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoSawTheSecondHostageCatchesHimAndNotTheHero()
    {
        yield return WakeUpWithSecondHostage();
        GuardBrain guard = Team.Guards[0];

        Team.OtherWasSeen(guard);
        Assert.IsTrue(Team.ChasesTheOther(guard));
        yield return WaitUntilTheOtherIsCaught();

        Assert.IsNotNull(other.CaughtBecause, "The guard gets to the second hostage.");
        Assert.AreEqual(0, Catches, "The hero stayed in his cell, and nobody takes him.");
        Assert.IsFalse(Team.ChasesTheOther(guard), "After the catch the guard goes back to his day.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator ACheckThatFindsOnlyTheHeroSendsTheGuardAfterTheOther()
    {
        yield return WakeUpWithSecondHostage();
        other.IsInCell = false;

        Team.LookIntoTheCell(Team.Guards[0]);
        yield return WaitUntilTheOtherIsCaught();

        Assert.IsNotNull(other.CaughtBecause, "One mattress was empty, and the guard ran after the one who was missing.");
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhenTheSecondHostageLeavesTheGuardGoesBackToHisDay()
    {
        yield return WakeUpWithSecondHostage();
        GuardBrain guard = Team.Guards[0];
        Team.OtherWasSeen(guard);

        other.IsThere = false;
        Team.ForgetTheOther();

        Assert.IsFalse(Team.ChasesTheOther(guard));
        Assert.IsFalse(guard.IsChasing);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardCanLoseTheSecondHostageAndThenSearchesTheCell()
    {
        yield return WakeUpWithSecondHostage();
        GuardBrain guard = Team.Guards[0];
        Team.OtherWasSeen(guard);

        // He got away: he is back in the cell before the guard sees him again.
        other.Place = Team.HeroPlace;
        other.IsInCell = true;
        float limit = Time.time + ChaseLimitSeconds;
        yield return new WaitUntil(() => !guard.IsChasing || Time.time > limit);

        Assert.IsNull(other.CaughtBecause, "The guard lost him, as he can lose the hero.");
        Assert.IsTrue(guard.IsSentTo(guard.Plan.searchTheCell), "Now he goes to search the cell.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverSearchedForTheSecondHostageStopsWhenAnotherGuardCaughtHim()
    {
        yield return WakeUpWithSecondHostage();
        Team.CameraSawOther();
        GuardBrain searcher = null;
        GuardBrain catcher = null;
        foreach (GuardBrain guard in Team.Guards)
        {
            if (guard.IsSentTo(guard.Plan.searchTheCell))
            {
                searcher = guard;
            }
            else
            {
                catcher = guard;
            }
        }
        Assert.IsNotNull(searcher, "The camera sent a guard.");

        Team.OtherWasSeen(catcher);
        Team.Catch(catcher);
        float limit = Time.time + ChaseLimitSeconds;
        yield return new WaitUntil(() => !searcher.IsSentTo(searcher.Plan.searchTheCell) || Time.time > limit);

        Assert.AreEqual(1, other.TimesCaught, "One mistake is one catch.");
        Assert.IsFalse(Team.ChasesTheOther(searcher));
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator ACameraOnTheShowingComputerTellsTheThinkingOne()
    {
        yield return WakeUpWithSecondHostage();
        other.GuardsThinkElsewhere = true;

        Team.CameraSawHero();

        Assert.IsTrue(other.CameraWasTold);
        Assert.IsFalse(Team.IsLookingForHim, "The guards of this computer only show: they don't start a search here.");
    }
}
