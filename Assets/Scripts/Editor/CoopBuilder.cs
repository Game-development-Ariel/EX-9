using Fusion;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds what the game for two needs, as prefabs: the hostage the other player sees (HostageBuilder), what the two share (Shared Day),
/// and the object that connects the two players (CoopGame), with its waiting room. The scenes of the levels don't change: CoopStarter puts the game for two into a level
/// when the player chose it in the menu. Run it from Tools > Tunnel > Build Game For Two after changing this builder.
/// </summary>
public static class CoopBuilder
{
    private const string PrefabsFolder = "Assets/Prefabs/Coop";
    private const string ResourcesFolder = "Assets/Resources/Coop";
    private const string HostagePath = PrefabsFolder + "/Hostage.prefab";
    private const string SharedDayPath = PrefabsFolder + "/Shared Day.prefab";
    // CoopStarter loads it by this name.
    private const string GamePath = ResourcesFolder + "/Coop Game.prefab";

    [MenuItem("Tools/Tunnel/Build Game For Two")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory(PrefabsFolder);
        System.IO.Directory.CreateDirectory(ResourcesFolder);
        AssetDatabase.Refresh();
        GameObject hostage = HostageBuilder.Build(HostagePath);
        GameObject sharedDay = BuildSharedDay();
        BuildGame(hostage.GetComponent<NetworkObject>(), sharedDay.GetComponent<NetworkObject>());
        AssetDatabase.SaveAssets();
        Debug.Log("The game for two is done and saved");
    }

    /// <summary>What the two players share. One object for the whole room, with a part for every shared thing.</summary>
    private static GameObject BuildSharedDay()
    {
        var day = new GameObject("Shared Day");
        // It belongs to the first player in the room. When he leaves, it passes to the one who stays.
        day.AddComponent<NetworkObject>().Flags |= NetworkObjectFlags.MasterClientObject;
        SetupTools.SetField(day.AddComponent<SharedGuards>(), "playerCaught", GameAssets.PlayerCaught);
        day.AddComponent<SharedHope>();
        day.AddComponent<SharedTunnel>();
        day.AddComponent<SharedCellCheck>();
        SetupTools.SetField(day.AddComponent<SharedCell>(), "playerCaught", GameAssets.PlayerCaught);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(day, SharedDayPath);
        Object.DestroyImmediate(day);
        return prefab;
    }

    private static void BuildGame(NetworkObject hostage, NetworkObject sharedDay)
    {
        var game = new GameObject("Coop Game");
        CoopGame coop = game.AddComponent<CoopGame>();
        SetupTools.SetField(coop, "hostagePrefab", hostage);
        SetupTools.SetField(coop, "sharedDayPrefab", sharedDay);
        WaitingRoomBuilder.Build(game.transform, coop);
        PrefabUtility.SaveAsPrefabAsset(game, GamePath);
        Object.DestroyImmediate(game);
    }
}
