/// <summary>
/// What the player chose in the main menu: to play alone, or with a friend. It is kept between scenes,
/// so the level that opens knows whether to look for a second hostage.
/// </summary>
public static class CoopChoice
{
    /// <summary>True when the player asked to play with a friend.</summary>
    public static bool IsOn { get; set; }
}
