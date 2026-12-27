using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Tests of the waiting room of the game for two, in the real scene of the last night and in a room that only this
/// computer knows: the night waits under the dark screen, and starts when the player chooses to go on alone.
/// The meeting of two real players is tested in TwoComputersTests.
/// </summary>
public class WaitingRoomTests
{
    private const int TestLimitMilliseconds = 120000;
    private const int FramesToLoad = 3;
    private const float Silent = 0f;
    private const float NormalSpeed = 1f;
    // The dark needs a moment to fade. This is much longer, in real seconds.
    private const float FadeLimitSeconds = 10f;

    private WaitingRoom room;

    [UnityTearDown]
    public IEnumerator LeaveTheScene()
    {
        CoopChoice.IsOn = false;
        CoopChoice.IsOffline = false;
        Scene scene = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.CreateScene("After the Waiting " + Time.frameCount));
        yield return SceneManager.UnloadSceneAsync(scene);
    }

    private IEnumerator OpenTheLevelForTwo()
    {
        AudioListener.volume = Silent;
        RestartNote.Clear();
        PlayerSession.Current.PlayAsGuest();
        CoopChoice.IsOn = true;
        CoopChoice.IsOffline = true;
        SceneManager.LoadScene(GameFiles.Level(GameFiles.Hard).sceneName);
        for (int i = 0; i < FramesToLoad; i++)
        {
            yield return null;
        }
        room = Object.FindAnyObjectByType<WaitingRoom>();
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheNightWaitsWhileThePlayerWaits()
    {
        yield return OpenTheLevelForTwo();

        Assert.IsNotNull(room);
        Assert.IsTrue(room.IsOpen);
        Assert.IsTrue(GameTime.IsStopped, "The hero does nothing under the dark screen.");
        Assert.AreEqual(0f, Time.timeScale, "The guards don't start their night before the two are here.");
        Assert.IsFalse(Object.FindAnyObjectByType<PauseMenu>().enabled, "Escape belongs to the waiting room.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverGoesOnAloneStartsTheNight()
    {
        yield return OpenTheLevelForTwo();

        room.GoOnAlone();
        float limit = Time.realtimeSinceStartup + FadeLimitSeconds;
        yield return new WaitUntil(() => !room.IsOpen || Time.realtimeSinceStartup > limit);

        Assert.IsFalse(room.IsOpen, "The dark faded.");
        Assert.IsFalse(GameTime.IsStopped);
        Assert.AreEqual(NormalSpeed, Time.timeScale);
        Assert.IsTrue(Object.FindAnyObjectByType<PauseMenu>().enabled, "From now on Escape opens the pause window again.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator LeavingTheLevelFromTheWaitingRoomLetsTheTimeGo()
    {
        yield return OpenTheLevelForTwo();
        Assert.IsTrue(GameTime.IsStopped);

        Scene scene = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.CreateScene("Out of the Waiting " + Time.frameCount));
        yield return SceneManager.UnloadSceneAsync(scene);

        Assert.IsFalse(GameTime.IsStopped, "The next scene must not start with the time stopped.");
    }
}
