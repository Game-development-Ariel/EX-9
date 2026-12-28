using System.Collections;
using Fusion;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// A test of the game for two with a real room on the internet. It is run by hand, on two copies of the project at the same time:
/// each copy runs this same test, the two meet in one room, and each does its part and checks what it gets from the other.
/// The copy that came first is where the guards think ("the first player"), the other one is "the second player".
/// It is not part of the usual tests (it is Explicit), because it needs the internet and a second copy.
/// Every step writes a line that starts with "TWO" to the log, so the two logs can be read side by side.
/// </summary>
public class TwoComputersTests : DayTests
{
    private const string LogStart = "TWO ";
    private const int TwoPlayers = 2;
    private const int FramesPerSecond = 60;
    private const float RealSpeed = 1f;
    private const float MeasuredTime = 0f;

    // Waiting for the other copy to open its editor and come into the room, in seconds.
    private const float RoomLimitSeconds = 300f;
    private const int WholeTestMilliseconds = 900000;

    // The moments of the test, in seconds after the two met. The two copies meet within a second or two of each other,
    // so there are some seconds between the act of one and the check of the other.
    private const float FirstActsAt = 5f;
    private const float SecondChecksAt = 14f;
    private const float SecondActsAt = 16f;
    private const float FirstGoesHomeAt = 20f;
    private const float FirstChecksAt = 26f;
    private const float FirstLosesAllHopeAt = 28f;
    private const float SecondChecksPrayerAt = 33f;
    private const float SecondWalksOutAt = 36f;
    private const float CatchLimitSeconds = 120f;
    private const float GoodbyeLimitSeconds = 200f;
    private const float SecondsToSayGoodbye = 8f;

    private const int HopeLostByFirst = 10;
    private const int HopeGivenBySecond = 4;
    // Being close to each other gives a little hope by itself, so the two numbers are compared with this much room.
    private const int HopeRoom = 3;
    private const int HopeOfTheLastPrayer = 25;
    private const int OneMeter = 1;
    private const int TwoMeters = 2;
    // More holding than any meter needs, in seconds.
    private const float LongHold = 1000f;
    // A guard that walks is at least this far from where he was, in meters.
    private const float MovedMeters = 0.5f;
    // The second player stands this far in front of a guard, in meters.
    private const float InFrontOfGuard = 2f;

    // Half a second of work: a part of a meter, and not all of it.
    private const float ShortHold = 0.5f;

    // So little work in a frame that the stones don't finish while the guards come.
    private const float TouchSeconds = 0.0001f;

    private Hope hope;
    private Door door;
    private HiddenWay way;
    private DigSite site;
    private float metAt;

    [TearDown]
    public void PlayAloneAgain()
    {
        CoopChoice.IsOn = false;
        CoopChoice.StartsAtOnce = false;
        Application.targetFrameRate = -1;
        LogAssert.ignoreFailingMessages = false;
    }

    private float SecondsTogether => Time.realtimeSinceStartup - metAt;

    private static void Note(string words)
    {
        Debug.Log(LogStart + words);
    }

    private IEnumerator WaitUntilSecond(float second)
    {
        yield return new WaitUntil(() => SecondsTogether >= second);
    }

    /// <summary>Two players who come in at the same moment may each open a room. The one who waits looks again, so they meet.</summary>
    [UnityTest]
    [Explicit]
    [Timeout(WholeTestMilliseconds)]
    public IEnumerator TwoWhoWaitMeetInTheWaitingRoom()
    {
        CoopChoice.IsOn = true;
        LogAssert.ignoreFailingMessages = true;
        yield return WakeUpIn(GameFiles.Hard);
        CoopGame game = Object.FindAnyObjectByType<CoopGame>();
        WaitingRoom room = Object.FindAnyObjectByType<WaitingRoom>();
        float limit = Time.realtimeSinceStartup + RoomLimitSeconds;
        yield return new WaitUntil(() => !room.IsOpen || Time.realtimeSinceStartup > limit);
        Note($"the waiting is over: {!room.IsOpen}. players {game.PlayersNow}");
        Assert.IsFalse(room.IsOpen, "The dark is gone, and the night started.");
        Assert.AreEqual(TwoPlayers, game.PlayersNow);
        // The other copy needs a moment to see the same.
        yield return new WaitForSecondsRealtime(SecondsToSayGoodbye);
    }

    [UnityTest]
    [Explicit]
    [Timeout(WholeTestMilliseconds)]
    public IEnumerator TwoHostagesShareTheNight()
    {
        yield return Meet();
        bool guardsThinkHere = !Team.Other.GuardsThinkElsewhere;
        Note($"met. guards think here: {guardsThinkHere}. hope {hope.Current}, meters {site.MetersDug}");
        yield return guardsThinkHere ? FirstPlayer() : SecondPlayer();
    }

    /// <summary>
    /// The second player moves stones in the wall and doesn't stop. The guards think on the first computer,
    /// and they have to hear him there, come, and take him and not the first player, who is quiet in the same cell.
    /// </summary>
    [UnityTest]
    [Explicit]
    [Timeout(WholeTestMilliseconds)]
    public IEnumerator TheGuardsHearTheSecondPlayer()
    {
        yield return Meet();
        bool guardsThinkHere = !Team.Other.GuardsThinkElsewhere;
        Note($"met. guards think here: {guardsThinkHere}");
        yield return WaitUntilSecond(FirstActsAt);
        float limit = Time.realtimeSinceStartup + CatchLimitSeconds;
        if (guardsThinkHere)
        {
            yield return new WaitUntil(() => !Team.Other.IsThere || Time.realtimeSinceStartup > limit + SecondsToSayGoodbye);
            Note($"the other left: {!Team.Other.IsThere}. my catches: {Catches}");
            Assert.AreEqual(0, Catches, "The first player was quiet, and nobody took him.");
            yield break;
        }
        while (Catches == 0 && Time.realtimeSinceStartup < limit)
        {
            // A touch every frame, so short that the stones never finish.
            way.StonesToMove.Hold(TouchSeconds);
            yield return null;
        }
        string reason = Object.FindAnyObjectByType<LastCatch>().Reason;
        Note($"second was caught {Catches} times: {reason}");
        Assert.AreEqual(1, Catches, "The guards of the first computer heard the second player and came.");
        yield return Object.FindAnyObjectByType<NetworkRunner>().Shutdown();
    }

    /// <summary>Opens the night, and waits until both copies are in one room.</summary>
    private IEnumerator Meet()
    {
        CoopChoice.IsOn = true;
        // This test is about the night itself, and not about the waiting room before it.
        CoopChoice.StartsAtOnce = true;
        // The guards may say things in the log while they chase. The test checks what it needs by itself.
        LogAssert.ignoreFailingMessages = true;
        yield return WakeUpIn(GameFiles.Hard);
        // The room is real, so the time is real too: no fast clock here. The sound stays off.
        Time.captureDeltaTime = MeasuredTime;
        Time.timeScale = RealSpeed;
        Application.targetFrameRate = FramesPerSecond;
        hope = Object.FindAnyObjectByType<Hope>();
        site = Object.FindAnyObjectByType<DigSite>();
        door = Object.FindAnyObjectByType<Door>();
        way = Object.FindAnyObjectByType<HiddenWay>();
        CoopGame game = Object.FindAnyObjectByType<CoopGame>();

        float limit = Time.realtimeSinceStartup + RoomLimitSeconds;
        yield return new WaitUntil(() =>
            (game.PlayersNow == TwoPlayers && Team.Other != null && HostageAvatar.Other != null)
            || Time.realtimeSinceStartup > limit);
        Assert.AreEqual(TwoPlayers, game.PlayersNow, "The two copies are in one room.");
        Assert.IsNotNull(Team.Other, "The shared day got here.");
        Assert.IsNotNull(HostageAvatar.Other, "The hostage of the other player got here.");
        metAt = Time.realtimeSinceStartup;

        yield return null;
        Assert.IsTrue(GameTime.WorldGoesOn, "With two in the room nobody can stop the guards of the other.");
    }

    // ---------------------------------------------------------------- the player where the guards think

    private IEnumerator FirstPlayer()
    {
        Assert.IsTrue(Team.Guards[0].enabled, "The guards think on this computer.");

        yield return WaitUntilSecond(FirstActsAt);
        int hopeBefore = hope.Current;
        hope.Lose(HopeLostByFirst, "test");
        yield return DigOneMeter();
        Note($"first acted. hope {hopeBefore} -> {hope.Current}, meters {site.MetersDug}");
        Assert.AreEqual(OneMeter, site.MetersDug);
        int hopeAfterMine = hope.Current;
        // He digs a part of the next meter, opens the door and the blanket, and crawls into the shaft.
        site.CurrentBlock.Dig.Hold(ShortHold);
        site.CurrentBlock.Dig.Release();
        door.GetComponent<Interactable>().Hold(0f);
        way.LiftBlanket();
        Vector3 home = Walker.Hero.position;
        PutHeroAt(Layout.TileCenter(Layout.FindAll(LevelLayout.ShaftFloor)[0]));
        yield return WaitUntilSecond(FirstGoesHomeAt);
        PutHeroAt(home);

        yield return WaitUntilSecond(FirstChecksAt);
        Note($"first checks. hope {hope.Current}, meters {site.MetersDug}");
        Assert.AreEqual(TwoMeters, site.MetersDug, "The meter of the second player got here.");
        Assert.IsTrue(way.IsCovered, "The second player hung the blanket, and it hangs here too.");
        Assert.AreEqual(hopeAfterMine + HopeGivenBySecond, hope.Current, HopeRoom, "The hope the second player got is here too.");

        yield return WaitUntilSecond(FirstLosesAllHopeAt);
        hope.Lose(hope.Current, "test");
        yield return WaitUntilSecond(SecondChecksPrayerAt);
        Note($"first after the last prayer. hope {hope.Current}");
        Assert.AreEqual(HopeOfTheLastPrayer, hope.Current, HopeRoom, "The last prayer gave its hope once.");

        // The second player walks out to a guard. Here that guard has to run after him, and then the second player leaves.
        bool wasChased = false;
        float limit = Time.realtimeSinceStartup + GoodbyeLimitSeconds;
        while (Team.Other.IsThere && Time.realtimeSinceStartup < limit)
        {
            foreach (GuardBrain guard in Team.Guards)
            {
                if (Team.ChasesTheOther(guard) && !wasChased)
                {
                    wasChased = true;
                    Note($"guard {guard.name} runs after the other hostage, who is at {HostageAvatar.Other.transform.position}");
                }
            }
            yield return null;
        }
        Note($"the other left: {!Team.Other.IsThere}. was chased: {wasChased}. my catches: {Catches}");
        Assert.IsTrue(wasChased, "A guard ran after the second player.");
        Assert.IsFalse(Team.Other.IsThere, "The second player left the room at the end of his test.");
        Assert.AreEqual(0, Catches, "Nobody took the first player, who stayed in his cell.");
    }

    // ---------------------------------------------------------------- the player who is shown the guards

    private IEnumerator SecondPlayer()
    {
        Assert.IsFalse(Team.Guards[0].enabled, "The guards don't think on this computer.");
        Vector3[] placesAtStart = GuardPlaces();

        yield return WaitUntilSecond(SecondChecksAt);
        float farthest = 0f;
        Vector3[] placesNow = GuardPlaces();
        for (int i = 0; i < placesNow.Length; i++)
        {
            farthest = Mathf.Max(farthest, Vector3.Distance(placesAtStart[i], placesNow[i]));
        }
        Note($"second checks. hope {hope.Current}, meters {site.MetersDug}, a guard moved {farthest:0.0} m");
        Assert.Greater(farthest, MovedMeters, "The guards walk here as they walk on the first computer.");
        Assert.AreEqual(OneMeter, site.MetersDug, "The meter of the first player got here.");
        HostageAct act = HostageAvatar.Other.GetComponent<HostagePoses>().Act;
        Note($"second sees. door {door.IsOpen}, way {way.State}, covered {way.IsCovered}, earth {site.CurrentBlock.Dig.Progress:0.00}, low {act.IsLow}, holds {act.Holds}");
        Assert.IsTrue(door.IsOpen, "The first player opened the door, and it is open here too.");
        Assert.IsTrue(way.IsOpen, "He pushed the blanket aside, and the hole is seen here too.");
        Assert.Greater(site.CurrentBlock.Dig.Progress, 0f, "The part of a meter he dug is dug here too.");
        Assert.IsTrue(act.IsLow, "He crawls in the shaft, and his body here is on its hands and knees.");
        int hopeOfFirst = hope.Current;

        yield return WaitUntilSecond(SecondActsAt);
        hope.Add(HopeGivenBySecond, "test");
        way.Follow(WayState.Open, true);
        yield return DigOneMeter();
        Note($"second acted. hope {hopeOfFirst} -> {hope.Current}, meters {site.MetersDug}");
        Assert.AreEqual(TwoMeters, site.MetersDug);

        yield return WaitUntilSecond(SecondChecksPrayerAt);
        Note($"second after the last prayer. hope {hope.Current}");
        Assert.AreEqual(HopeOfTheLastPrayer, hope.Current, HopeRoom, "One hope ran out, and one prayer brought it back.");

        yield return WaitUntilSecond(SecondWalksOutAt);
        Note($"second walks out. hope {hope.Current}, the other hostage is at {HostageAvatar.Other.transform.position}");
        // He stands in front of a guard until that guard, who thinks on the other computer, has him.
        Transform hero = Object.FindAnyObjectByType<FirstPersonMovement>().transform;
        hero.GetComponent<CharacterController>().enabled = false;
        Transform guard = Team.Guards[0].transform;
        float limit = Time.realtimeSinceStartup + CatchLimitSeconds;
        while (Catches == 0 && Time.realtimeSinceStartup < limit)
        {
            Vector3 place = guard.position + guard.forward * InFrontOfGuard;
            hero.position = new Vector3(place.x, hero.position.y, place.z);
            yield return null;
        }
        Note($"second was caught {Catches} times");
        Assert.AreEqual(1, Catches, "The guard of the first computer caught the second player, and he was told.");

        // The internet is gone in the middle of the night: the guards of this computer have to think again.
        yield return Object.FindAnyObjectByType<NetworkRunner>().Shutdown();
        yield return new WaitForSeconds(1f);
        Assert.IsNull(Team.Other);
        Assert.IsTrue(Team.Guards[0].enabled, "The guards think here now.");
        Vector3[] placesAlone = GuardPlaces();
        float movedAlone = 0f;
        limit = Time.realtimeSinceStartup + CatchLimitSeconds;
        while (movedAlone < MovedMeters && Time.realtimeSinceStartup < limit)
        {
            Vector3[] now = GuardPlaces();
            for (int i = 0; i < now.Length; i++)
            {
                movedAlone = Mathf.Max(movedAlone, Vector3.Distance(placesAlone[i], now[i]));
            }
            yield return null;
        }
        Note($"second alone. a guard moved {movedAlone:0.0} m");
        Assert.Greater(movedAlone, MovedMeters, "And they walk.");
    }

    private Vector3[] GuardPlaces()
    {
        Vector3[] places = new Vector3[Team.Guards.Count];
        for (int i = 0; i < places.Length; i++)
        {
            places[i] = Team.Guards[i].transform.position;
        }
        return places;
    }

    private void PutHeroAt(Vector3 place)
    {
        CharacterController body = Walker.Hero.GetComponent<CharacterController>();
        // The controller would bring him back to where it knows he was.
        body.enabled = false;
        Walker.Hero.position = new Vector3(place.x, Walker.Hero.position.y, place.z);
        body.enabled = true;
    }

    /// <summary>Digs the next meter of earth as the hero's hands would, without walking to it.</summary>
    private IEnumerator DigOneMeter()
    {
        site.Open();
        // The dig site turns the next block on in its next frame.
        yield return null;
        yield return null;
        site.CurrentBlock.Dig.Hold(LongHold);
        yield return null;
    }
}
