using System.Collections.Generic;
using UnityEngine;

/// <summary>A second hostage for the tests, with no network: he stands where the test puts him, and remembers that he was caught.</summary>
public class FakeSecondHostage : ISecondHostage
{
    public bool GuardsThinkElsewhere { get; set; }
    public bool IsThere { get; set; } = true;
    public Vector3 Place { get; set; }
    public bool IsInCell { get; set; }
    public bool IsBehindTheWall { get; set; }

    public bool IsNoticedInTheTunnel { get; set; }
    public bool IsMovingStones { get; set; }

    /// <summary>The last thing he was told about a guard, or null.</summary>
    public string Thought { get; private set; }

    /// <summary>What the guards of the other computer were told that a guard here noticed.</summary>
    public List<GuardClue> Clues { get; } = new List<GuardClue>();

    /// <summary>Why he was caught, or null while he is free.</summary>
    public string CaughtBecause { get; private set; }

    /// <summary>How many times he was caught.</summary>
    public int TimesCaught { get; private set; }

    /// <summary>True when the guards of the other computer were told that a camera saw the hero.</summary>
    public bool CameraWasTold { get; private set; }

    public void TellThought(string words, float seconds)
    {
        Thought = words;
    }

    public void TellClue(GuardBrain guard, GuardClue clue)
    {
        Clues.Add(clue);
    }

    public void TellHeWasCaught(string reason)
    {
        CaughtBecause = reason;
        TimesCaught++;
    }

    public void TellCameraSawMe()
    {
        CameraWasTold = true;
    }
}
