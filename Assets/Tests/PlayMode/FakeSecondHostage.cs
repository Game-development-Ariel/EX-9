using UnityEngine;

/// <summary>A second hostage for the tests, with no network: he stands where the test puts him, and remembers that he was caught.</summary>
public class FakeSecondHostage : ISecondHostage
{
    public bool GuardsThinkElsewhere { get; set; }
    public bool IsThere { get; set; } = true;
    public Vector3 Place { get; set; }
    public bool IsInCell { get; set; }
    public bool IsBehindTheWall { get; set; }

    /// <summary>Why he was caught, or null while he is free.</summary>
    public string CaughtBecause { get; private set; }

    /// <summary>How many times he was caught.</summary>
    public int TimesCaught { get; private set; }

    /// <summary>True when the guards of the other computer were told that a camera saw the hero.</summary>
    public bool CameraWasTold { get; private set; }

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
