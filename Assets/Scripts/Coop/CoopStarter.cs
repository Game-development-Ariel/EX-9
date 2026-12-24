using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds the game for two to a level when the player chose to play with a friend. The scenes of the levels stay as they are:
/// the object that connects the two players (CoopGame) is a prefab, and it is put into the level after the level opens.
/// </summary>
public static class CoopStarter
{
    // The prefab of CoopGame, inside a Resources folder, without the file ending.
    private const string GamePrefab = "Coop/Coop Game";

    // Unity calls this once, before the first scene opens.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ListenToScenes()
    {
        SceneManager.sceneLoaded += AddTheGameForTwo;
    }

    private static void AddTheGameForTwo(Scene scene, LoadSceneMode mode)
    {
        // Only a level with guards who think is played by two. The menu and the ending are not.
        if (CoopChoice.IsOn && Object.FindAnyObjectByType<GuardTeam>() != null)
        {
            Object.Instantiate(Resources.Load<CoopGame>(GamePrefab));
        }
    }
}
