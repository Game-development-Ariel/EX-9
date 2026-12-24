using UnityEngine;

/// <summary>
/// The numbers of the game for two hostages, with no Unity objects and no network, so they can be tested:
/// how fast they dig alone and together, who hears a knock, how being close raises the hope,
/// what a cell check finds, and when the fresh meters of the tunnel fall in.
/// </summary>
public static class CoopRules
{
    // One hostage at the earth digs alone. Two dig together.
    private const int DiggersTogether = 2;

    // Seconds in a minute, for the hope that being close gives.
    private const float SecondsInMinute = 60f;

    /// <summary>
    /// Seconds a meter takes. One digs and the other carries the earth away, so together a meter takes
    /// secondsTogether, and whoever digs alone needs timesLongerAlone as much.
    /// </summary>
    public static float DigSeconds(float secondsTogether, int hostagesAtTheEarth, float timesLongerAlone)
    {
        return hostagesAtTheEarth >= DiggersTogether ? secondsTogether : secondsTogether * timesLongerAlone;
    }

    /// <summary>True when a knock on the wall is heard by the other hostage: he is close enough to it.</summary>
    public static bool HearsKnock(Vector3 knockPlace, Vector3 listenerPlace, float knockRange)
    {
        return Vector3.Distance(knockPlace, listenerPlace) <= knockRange;
    }

    /// <summary>True when the two are close enough to give each other strength.</summary>
    public static bool AreClose(Vector3 first, Vector3 second, float closeDistance)
    {
        return Vector3.Distance(first, second) <= closeDistance;
    }

    /// <summary>
    /// The time they spent close to each other after one frame, in seconds. It grows only while they are close,
    /// and it is kept when they part, so short moments add up.
    /// </summary>
    public static float NextSecondsClose(float secondsClose, bool areClose, float deltaTime)
    {
        return areClose ? secondsClose + deltaTime : secondsClose;
    }

    /// <summary>How many whole points of hope the time they spent close is worth.</summary>
    public static int HopeForBeingClose(float secondsClose, float hopePerMinuteClose)
    {
        return Mathf.FloorToInt(secondsClose * hopePerMinuteClose / SecondsInMinute);
    }

    /// <summary>The seconds that pay for these points of hope. What is left of the time waits for the next point.</summary>
    public static float SecondsPaidFor(int hopePoints, float hopePerMinuteClose)
    {
        return hopePoints * SecondsInMinute / hopePerMinuteClose;
    }

    /// <summary>True when a cell check finds everything in order: every hostage is where a prisoner should be.</summary>
    public static bool CellCheckPasses(bool[] isInHisPlace)
    {
        foreach (bool inPlace in isInHisPlace)
        {
            if (!inPlace)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// True when a catch makes the fresh meters fall in. Only whoever was in the tunnel had to support it:
    /// when the one outside is caught, the other still has the time.
    /// </summary>
    public static bool FreshMetersFallIn(bool caughtOneWasInTheTunnel)
    {
        return caughtOneWasInTheTunnel;
    }

    /// <summary>The hope a prayer gives. When both pray on their mattresses it gives timesMoreTogether as much.</summary>
    public static int PrayerGain(int gainAlone, bool bothPray, int timesMoreTogether)
    {
        return bothPray ? gainAlone * timesMoreTogether : gainAlone;
    }
}
