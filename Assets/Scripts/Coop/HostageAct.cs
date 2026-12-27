/// <summary>What the hands of a hostage work on, as the other player sees it.</summary>
public enum HostageWork
{
    None,

    /// <summary>His hands reach for a thing: the door, the blanket, food he takes.</summary>
    Reaches,
    Prays,
    MovesStones,
    DigsEarth,
}

/// <summary>Everything a hostage does now that is seen on his body. HostageActs sends it, and HostagePoses shows it.</summary>
public struct HostageAct
{
    /// <summary>He is on his hands and knees.</summary>
    public bool IsLow;

    public HostageWork Work;

    /// <summary>What is in his hand.</summary>
    public HeldThing Holds;

    /// <summary>How much of the meal is done, from 0 to 1. 0 when he doesn't eat.</summary>
    public float MealPart;

    /// <summary>True while the spade is in his hands and hits.</summary>
    public bool Strikes => Work == HostageWork.MovesStones || Work == HostageWork.DigsEarth;
}
