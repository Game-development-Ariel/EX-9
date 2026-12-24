using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Tests of how the game for two starts: a level that was chosen "with a friend" gets the object that connects the players,
/// and a level that is played alone doesn't. The room itself needs the internet and a second player, so it is not tested here.
/// </summary>
public class CoopStartTests : DayTests
{
    [TearDown]
    public void PlayAloneAgain()
    {
        CoopChoice.IsOn = false;
        LogAssert.ignoreFailingMessages = false;
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator ALevelForTwoLooksForTheOtherHostage()
    {
        CoopChoice.IsOn = true;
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
