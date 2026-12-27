using Fusion;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds what the game for two needs, as prefabs: the hostage the other player sees, and the object that connects
/// the two players (CoopGame), with its waiting room. The scenes of the levels don't change: CoopStarter puts the game for two into a level
/// when the player chose it in the menu. Run it from Tools > Tunnel > Build Game For Two after changing this builder.
/// </summary>
public static class CoopBuilder
{
    private const string PrefabsFolder = "Assets/Prefabs/Coop";
    private const string ResourcesFolder = "Assets/Resources/Coop";
    private const string HostagePath = PrefabsFolder + "/Hostage.prefab";
    private const string SharedDayPath = PrefabsFolder + "/Shared Day.prefab";
    // A level sound: they are in the folder Level of the sounds.
    private const string KnockSound = "Level/DigKnock1";
    // Fully 3D: the knock comes from where the other hostage stands.
    private const float SoundIn3D = 1f;
    // CoopStarter loads it by this name.
    private const string GamePath = ResourcesFolder + "/Coop Game.prefab";

    // ---- what the other hostage wears. The numbers are web colors, as for the guards.
    private static readonly Color ShirtColor = GuardBodyBuilder.Hex(0x6b675f);
    private static readonly Color TrousersColor = GuardBodyBuilder.Hex(0x3b3a37);
    private static readonly Color SkinColor = GuardBodyBuilder.Hex(0x9c7355);
    private static readonly Color HairColor = GuardBodyBuilder.Hex(0x1c1814);

    // ---- his body, in meters. Heights of the upper body are above the hip.
    private const float HipHeight = 0.84f;
    private const float HipWidth = 0.1f;
    private const float LegLength = 0.8f;
    private const float LegTop = 0.08f;
    private const float LegBottom = 0.06f;
    private static readonly Vector3 FootPlace = new Vector3(0f, -0.8f, 0.04f);
    private static readonly Vector3 FootSize = new Vector3(0.09f, 0.06f, 0.22f);
    private static readonly Vector3 TorsoPlace = new Vector3(0f, 0.28f, 0f);
    private const float TorsoTop = 0.18f;
    private const float TorsoBottom = 0.15f;
    private const float TorsoLength = 0.6f;
    private static readonly Vector3 TorsoFlat = new Vector3(1f, 1f, 0.65f);
    private const float ShoulderHeight = 0.52f;
    private const float ShoulderWidth = 0.23f;
    private const float ArmLength = 0.58f;
    private const float ArmTop = 0.055f;
    private const float ArmBottom = 0.04f;
    private const float HandSize = 0.08f;
    private const float HeadHeight = 0.72f;
    private const float HeadSize = 0.22f;
    private static readonly Vector3 HairPlace = new Vector3(0f, 0.035f, -0.015f);
    private const float HairSize = 0.225f;

    // ---- the light of his lamp, as the other player sees it
    private static readonly Vector3 LampPlace = new Vector3(0.25f, 1.1f, 0.3f);
    private static readonly Color LampColor = new Color(1f, 0.85f, 0.6f);
    private const float LampRange = 6f;
    private const float LampIntensity = 2.2f;

    [MenuItem("Tools/Tunnel/Build Game For Two")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory(PrefabsFolder);
        System.IO.Directory.CreateDirectory(ResourcesFolder);
        AssetDatabase.Refresh();
        GameObject hostage = BuildHostage();
        GameObject sharedDay = BuildSharedDay();
        BuildGame(hostage.GetComponent<NetworkObject>(), sharedDay.GetComponent<NetworkObject>());
        AssetDatabase.SaveAssets();
        Debug.Log("The game for two is done and saved");
    }

    private static GameObject BuildHostage()
    {
        var hostage = new GameObject("Hostage");
        // Fusion's parts: the object itself, and the part that sends its place and its turn.
        // When the player who owns him leaves the room, his hostage goes with him.
        hostage.AddComponent<NetworkObject>().Flags |= NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
        hostage.AddComponent<NetworkTransform>();
        Transform body = BuildBody(hostage);

        Light lamp = SetupTools.Child(hostage.transform, "Lamp Light").AddComponent<Light>();
        lamp.transform.localPosition = LampPlace;
        lamp.type = LightType.Point;
        lamp.color = LampColor;
        lamp.range = LampRange;
        lamp.intensity = LampIntensity;
        lamp.enabled = false;

        HostageAvatar avatar = hostage.AddComponent<HostageAvatar>();
        SetupTools.SetField(avatar, "body", body.gameObject);
        SetupTools.SetField(avatar, "lampLight", lamp);

        AudioSource knock = hostage.AddComponent<AudioSource>();
        knock.clip = GameAssets.Sound(KnockSound);
        knock.playOnAwake = false;
        knock.spatialBlend = SoundIn3D;
        knock.rolloffMode = AudioRolloffMode.Linear;
        SetupTools.SetField(avatar, "knockSound", knock);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(hostage, HostagePath);
        Object.DestroyImmediate(hostage);
        return prefab;
    }

    /// <summary>A thin man in worn clothes, barefoot. His legs and arms hang from pivots, so GuardBody can swing them when he walks.</summary>
    private static Transform BuildBody(GameObject hostage)
    {
        Material shirt = GuardBodyBuilder.Cloth("HostageShirt", ShirtColor);
        Material trousers = GuardBodyBuilder.Cloth("HostageTrousers", TrousersColor);
        Material skin = GuardBodyBuilder.Cloth("HostageSkin", SkinColor);

        Transform body = SetupTools.Child(hostage.transform, "Body").transform;
        Transform upper = SetupTools.Child(body, "Upper Body").transform;
        upper.localPosition = Vector3.up * HipHeight;
        GuardBodyBuilder.Round(upper, "Torso", TaperBuilder.Build("HostageTorso", TorsoTop, TorsoBottom, TorsoLength), TorsoPlace, shirt)
            .transform.localScale = TorsoFlat;
        Transform head = SetupTools.Child(upper, "Head").transform;
        head.localPosition = Vector3.up * HeadHeight;
        PropBuilder.Shape(head, "Face", PrimitiveType.Sphere, Vector3.zero, Vector3.one * HeadSize, skin);
        PropBuilder.Shape(head, "Hair", PrimitiveType.Sphere, HairPlace, Vector3.one * HairSize, GuardBodyBuilder.Cloth("HostageHair", HairColor));

        Transform leftArm = Limb(upper, "Left Arm", new Vector3(-ShoulderWidth, ShoulderHeight, 0f), "HostageArm", ArmTop, ArmBottom, ArmLength, shirt);
        Transform rightArm = Limb(upper, "Right Arm", new Vector3(ShoulderWidth, ShoulderHeight, 0f), "HostageArm", ArmTop, ArmBottom, ArmLength, shirt);
        foreach (Transform arm in new[] { leftArm, rightArm })
        {
            PropBuilder.Shape(arm, "Hand", PrimitiveType.Sphere, Vector3.down * ArmLength, Vector3.one * HandSize, skin);
        }
        Transform leftLeg = Limb(body, "Left Leg", new Vector3(-HipWidth, HipHeight, 0f), "HostageLeg", LegTop, LegBottom, LegLength, trousers);
        Transform rightLeg = Limb(body, "Right Leg", new Vector3(HipWidth, HipHeight, 0f), "HostageLeg", LegTop, LegBottom, LegLength, trousers);
        foreach (Transform leg in new[] { leftLeg, rightLeg })
        {
            PropBuilder.Shape(leg, "Foot", PrimitiveType.Cube, FootPlace, FootSize, skin);
        }

        GuardBody walk = hostage.AddComponent<GuardBody>();
        SetupTools.SetField(walk, "leftLeg", leftLeg);
        SetupTools.SetField(walk, "rightLeg", rightLeg);
        SetupTools.SetField(walk, "freeArm", leftArm);
        SetupTools.SetField(walk, "body", body);
        return body;
    }

    /// <summary>An arm or a leg: a pivot at its top, and a round part that hangs down from it.</summary>
    private static Transform Limb(Transform parent, string name, Vector3 top, string meshName, float topRadius, float bottomRadius, float length, Material material)
    {
        Transform pivot = SetupTools.Child(parent, name).transform;
        pivot.localPosition = top;
        GuardBodyBuilder.Round(pivot, "Limb", TaperBuilder.Build(meshName, topRadius, bottomRadius, length), Vector3.down * (length * Proportions.Half), material);
        return pivot;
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
