using NUnit.Framework;
using UnityEngine;

/// <summary>Tests of finding which part of the opening film plays at a given second.</summary>
public class OpeningTimelineTests
{
    private OpeningTimeline timeline;

    [SetUp]
    public void CreateTimeline()
    {
        timeline = ScriptableObject.CreateInstance<OpeningTimeline>();
        timeline.beats.Add(new OpeningBeat { name = "black", startSecond = 0f });
        timeline.beats.Add(new OpeningBeat { name = "party", startSecond = 3f });
        timeline.beats.Add(new OpeningBeat { name = "attack", startSecond = 18f });
    }

    [TearDown]
    public void DestroyTimeline()
    {
        Object.DestroyImmediate(timeline);
    }

    [Test]
    public void TheFirstPartPlaysAtTheStart()
    {
        Assert.AreEqual(0, timeline.BeatIndexAt(0f));
    }

    [Test]
    public void APartPlaysUntilTheNextOneStarts()
    {
        Assert.AreEqual(0, timeline.BeatIndexAt(2.9f));
        Assert.AreEqual(1, timeline.BeatIndexAt(3f));
        Assert.AreEqual(1, timeline.BeatIndexAt(17.9f));
    }

    [Test]
    public void TheLastPartPlaysUntilTheEnd()
    {
        Assert.AreEqual(2, timeline.BeatIndexAt(1000f));
    }

    [Test]
    public void NoPartPlaysBeforeTheFirstStarts()
    {
        timeline.beats[0].startSecond = 1f;

        Assert.AreEqual(-1, timeline.BeatIndexAt(0.5f));
    }

    [Test]
    public void AnEmptyTimelineHasNoPart()
    {
        timeline.beats.Clear();

        Assert.AreEqual(-1, timeline.BeatIndexAt(5f));
    }
}
