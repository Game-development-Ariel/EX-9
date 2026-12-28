using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Tests of what one hostage does and the other one sees, with no second computer: the door, the hole in the wall and the earth follow
/// the other hostage, and his body shows what he does. What really passes between two computers is in TwoComputersTests.
/// </summary>
public class SharedActionsTests : DayTests
{
    private const string HostagePath = "Assets/Prefabs/Coop/Hostage.prefab";
    private const float OneSecond = 1f;
    private const float HalfDug = 0.5f;
    // More holding than any work needs, in seconds.
    private const float LongHold = 1000f;
    // The ceiling of the shaft and of the tunnel, in meters.
    private const float LowCeiling = 1.2f;
    // A door that moved is turned at least this much, in degrees.
    private const float DoorMoved = 20f;

    private HiddenWay way;

    private IEnumerator WakeUpAtNight()
    {
        yield return WakeUpIn(GameFiles.Hard);
        BlindEveryone();
        way = Walker.Way;
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheDoorThatTheOtherOpenedSwingsHereToo()
    {
        yield return WakeUpAtNight();
        Door door = Object.FindAnyObjectByType<Door>();
        Quaternion closed = door.transform.rotation;

        door.Follow();
        yield return new WaitForSeconds(OneSecond);

        Assert.IsTrue(door.IsOpen);
        Assert.Greater(Quaternion.Angle(closed, door.transform.rotation), DoorMoved);
        Assert.IsFalse(door.GetComponent<Interactable>().enabled, "An open door is not opened again.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheHoleFollowsTheOtherHostage()
    {
        yield return WakeUpAtNight();

        way.Follow(WayState.Open, false);
        Assert.IsTrue(way.IsOpen, "The other one pushed the blanket aside.");
        Assert.IsTrue(way.LeavesSign, "And a guard can see the hole he left open.");

        way.Follow(WayState.Sealed, false);
        Assert.IsFalse(way.IsOpen);
        Assert.IsTrue(way.StonesToMove.enabled, "A guard closed it, and it can be opened again here.");

        way.MovedByOther = HalfDug;
        Assert.AreEqual(HalfDug, way.MovedPart, "The stones that the other one moves go one by one here too.");

        way.Follow(WayState.Open, false);
        Assert.IsTrue(way.IsOpen);
        Assert.IsFalse(way.StonesToMove.enabled);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator WhoeverIsInTheTunnelWhenTheHoleIsClosedCanOpenIt()
    {
        yield return WakeUpAtNight();
        way.LiftBlanket();
        yield return Walker.WalkTo(Layout.TileCenter(Layout.FindAll(LevelLayout.ShaftFloor)[0]), 1f);
        Assert.IsEmpty(Walker.Problem);

        way.CloseByGuard();
        way.HeroIsBehind = true;
        yield return null;
        yield return null;

        bool isInReach = false;
        foreach (Interactor one in Walker.Hero.GetComponentsInChildren<Interactor>())
        {
            isInReach |= one.Current == way.StonesToMove;
        }
        Assert.IsTrue(isInReach, "He is not buried: the stones can be cleared from inside.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AGuardWhoCaughtTheOtherClosesTheOpenHole()
    {
        yield return WakeUpAtNight();
        var other = new FakeSecondHostage { Place = Team.Guards[1].transform.position };
        Team.Other = other;
        way.LiftBlanket();

        Team.OtherWasSeen(Team.Guards[0]);
        Team.Catch(Team.Guards[0]);

        Assert.AreEqual(WayState.Sealed, way.State);
        StringAssert.Contains("shaft", other.CaughtBecause, "He is told that the hole was found.");
        Assert.AreEqual(0, Catches);
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator AMeterThatBothDigIsFinishedByOneOfThem()
    {
        yield return WakeUpAtNight();
        DigSite site = Object.FindAnyObjectByType<DigSite>();
        site.Open();
        site.OtherFinishes = true;
        yield return null;
        yield return null;
        Interactable earth = site.CurrentBlock.Dig;

        earth.FollowProgress(HalfDug);
        Assert.AreEqual(HalfDug, earth.Progress, "The part that the other one dug is dug here too.");
        earth.FollowProgress(0f);
        Assert.AreEqual(HalfDug, earth.Progress, "Earth that was dug doesn't come back.");

        earth.Hold(LongHold);
        Assert.AreEqual(0, site.MetersDug, "The other one finishes it.");

        site.OtherFinishes = false;
        yield return null;
        earth.Hold(LongHold);
        Assert.AreEqual(1, site.MetersDug, "He stopped digging, so this hostage finishes it.");
    }

    [UnityTest]
    [Timeout(TestLimitMilliseconds)]
    public IEnumerator TheBodyOfTheOtherShowsWhatHeDoes()
    {
        yield return WakeUpAtNight();
        GameObject body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HostagePath), Walker.Hero.position, Quaternion.identity);
        HostagePoses poses = body.GetComponent<HostagePoses>();
        int strokes = 0;
        poses.StrokeLanded += _ => strokes++;

        yield return new WaitForSeconds(OneSecond);
        Assert.Greater(TopOf(body), LowCeiling, "He stands.");
        Assert.AreEqual(0, strokes);

        poses.Act = new HostageAct { IsLow = true, Holds = HeldThing.Spade, Work = HostageWork.DigsEarth };
        yield return new WaitForSeconds(OneSecond + OneSecond);
        Assert.Less(TopOf(body), LowCeiling, "On his knees he fits under the ceiling of the tunnel.");
        Assert.Greater(strokes, 0, "His spade hits the earth.");
        Assert.IsTrue(body.transform.Find("Body/Held Things/Spade").gameObject.activeSelf, "The spade is in his hands.");
        Object.Destroy(body);
    }

    private static float TopOf(GameObject body)
    {
        float top = float.MinValue;
        foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
        {
            top = Mathf.Max(top, part.bounds.max.y);
        }
        return top - body.transform.position.y;
    }
}
