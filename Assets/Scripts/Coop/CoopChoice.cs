/// <summary>
/// What the player chose in the main menu: to play alone, or with a friend. It is kept between scenes,
/// so the level that opens knows whether to look for a second hostage.
/// </summary>
public static class CoopChoice
{
    /// <summary>True when the player asked to play with a friend.</summary>
    public static bool IsOn { get; set; }

    /// <summary>
    /// True when the game for two runs without the internet and without a second player: this player is alone in a room
    /// that only his computer knows. The automatic tests use it.
    /// </summary>
    public static bool IsOffline { get; set; }

    /// <summary>
    /// True when the level for two starts without its waiting room: the night begins at once, also before a second hostage came.
    /// The automatic tests use it.
    /// </summary>
    public static bool StartsAtOnce { get; set; }
}
