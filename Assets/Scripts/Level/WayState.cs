/// <summary>What closes the way out through the wall of the cell.</summary>
public enum WayState
{
    /// <summary>The loose stones that were always there.</summary>
    Stones,

    /// <summary>Nothing: he moved them.</summary>
    Open,

    /// <summary>The stones a guard put back.</summary>
    Sealed,
}
