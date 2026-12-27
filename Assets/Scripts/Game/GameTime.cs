using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stops the time of the game. A few things can stop it together (the pause window, the journal, a verse in the air),
/// and it moves again only when all of them let it go. Nothing else in the game touches Time.timeScale.
/// When two play, one of them can't stop the time of the other: then only the hero of this computer waits, and the world goes on.
/// </summary>
public static class GameTime
{
    private static readonly HashSet<object> stoppers = new HashSet<object>();

    // The speed before the time was stopped. The tests run the game faster than 1.
    private static float speed = 1f;
    private static bool timeStands;
    private static bool worldGoesOn;

    /// <summary>True while something holds the game. The keys of the hero do nothing then, also when the world goes on.</summary>
    public static bool IsStopped => stoppers.Count > 0;

    /// <summary>True while a second player is in the room: a pause here doesn't stop the guards, who are his too.</summary>
    public static bool WorldGoesOn
    {
        get => worldGoesOn;
        set
        {
            worldGoesOn = value;
            Follow();
        }
    }

    public static void Stop(object who)
    {
        stoppers.Add(who);
        Follow();
    }

    /// <summary>This one doesn't need the time to stand any more.</summary>
    public static void Go(object who)
    {
        stoppers.Remove(who);
        Follow();
    }

    private static void Follow()
    {
        bool shouldStand = IsStopped && !worldGoesOn;
        if (shouldStand == timeStands)
        {
            return;
        }
        timeStands = shouldStand;
        if (shouldStand)
        {
            speed = Time.timeScale;
        }
        // With a time scale of 0 nothing that uses Time.deltaTime moves: the guards, the film, the hero.
        Time.timeScale = shouldStand ? 0f : speed;
    }
}
