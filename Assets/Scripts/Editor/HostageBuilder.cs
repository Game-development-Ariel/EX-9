using System;
using Fusion;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Builds the prefab of a hostage in the game for two: the body the other player sees, with what it can hold, the light of his lamp,
/// what is heard from where he stands, and the parts of Fusion that send all of it.
/// </summary>
public static class HostageBuilder
{
    // ---- what he wears. The numbers are web colors, as for the guards.
    private static readonly Color ShirtColor = GuardBodyBuilder.Hex(0x2b2823);
    private static readonly Color TrousersColor = GuardBodyBuilder.Hex(0x151416);
    private static readonly Color SkinColor = GuardBodyBuilder.Hex(0x5c3a26);
    private static readonly Color HairColor = GuardBodyBuilder.Hex(0x0b0907);

    // ---- his body, in meters. Heights of the upper body are above the hip. An arm and a leg have a joint in their middle.
    private const float HipHeight = 0.84f;
    private const float HipWidth = 0.1f;
    private const float ThighLength = 0.4f;
    private const float ShinLength = 0.4f;
    private const float ThighTop = 0.08f;
    private const float Knee = 0.066f;
    private const float ShinBottom = 0.05f;
    private static readonly Vector3 FootPlace = new Vector3(0f, 0f, 0.04f);
    private static readonly Vector3 FootSize = new Vector3(0.09f, 0.06f, 0.22f);
    private static readonly Vector3 TorsoPlace = new Vector3(0f, 0.28f, 0f);
    private const float TorsoTop = 0.18f;
    private const float TorsoBottom = 0.15f;
    private const float TorsoLength = 0.6f;
    private static readonly Vector3 TorsoFlat = new Vector3(1f, 1f, 0.65f);
    private const float ShoulderHeight = 0.52f;
    private const float ShoulderWidth = 0.23f;
    private const float UpperArmLength = 0.3f;
    private const float ForearmLength = 0.28f;
    private const float ArmTop = 0.055f;
    private const float Elbow = 0.047f;
    private const float Wrist = 0.036f;
    private const float HandSize = 0.08f;
    private const float HeadHeight = 0.72f;
    private const float HeadSize = 0.22f;
    private static readonly Vector3 HairPlace = new Vector3(0f, 0.035f, -0.015f);
    private const float HairSize = 0.225f;

    // ---- what he can hold. In the model of the hero's hands every thing is under this name, and Thing is the thing without the hand.
    private const string HeldPrefix = "Held ";
    private const string ThingName = "Thing";
    // Where his hands are on the handle of the spade, in meters from the middle of the spade: at its end, and at its middle.
    private static readonly Vector3 RightGrip = new Vector3(0f, 0f, -0.2f);
    private static readonly Vector3 LeftGrip = Vector3.zero;

    // ---- the light of his lamp. It is a part of his upper body, so it goes down with him when he crawls
    private static readonly Vector3 LampPlace = new Vector3(0.25f, 0.28f, 0.28f);
    private static readonly Color LampColor = new Color(1f, 0.85f, 0.6f);
    private const float LampRange = 6f;
    private const float LampIntensity = 2.2f;

    // ---- what is heard from him. Fully 3D: it comes from where he stands. Distances are in meters
    private const float SoundIn3D = 1f;
    private const string KnockSound = "Level/DigKnock1";
    private const float SoundsHeight = 0.8f;
    private const float FullVolumeWithin = 1.5f;
    private const float WorkIsHeardWithin = 12f;
    private const float StrokeVolume = 0.5f;
    private const float StrokeChange = 0.06f;
    private const float TouchVolume = 0.5f;

    private const string MeshesPath = "Assets/Meshes/HostageBody.asset";

    public static GameObject Build(string path)
    {
        var hostage = new GameObject("Hostage");
        // Fusion's parts: the object itself, and the part that sends its place and its turn.
        // When the player who owns him leaves the room, his hostage goes with him.
        hostage.AddComponent<NetworkObject>().Flags |= NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;
        hostage.AddComponent<NetworkTransform>();
        Transform body = SetupTools.Child(hostage.transform, "Body").transform;
        HostagePoses poses = BuildBody(hostage, body, out Transform upper);
        BuildThings(body, poses);

        HostageActs acts = hostage.AddComponent<HostageActs>();
        SetupTools.SetField(acts, "poses", poses);

        HostageAvatar avatar = hostage.AddComponent<HostageAvatar>();
        SetupTools.SetField(avatar, "body", body.gameObject);
        SetupTools.SetField(avatar, "lampLight", BuildLamp(upper));
        SetupTools.SetField(avatar, "acts", acts);
        SetupTools.SetField(avatar, "sounds", BuildSounds(hostage, poses));
        SetupTools.SetField(avatar, "roomLight", RoomLightBaker.PrepareWhoWalks(hostage, MeshesPath));

        AudioSource knock = AddSource(hostage);
        knock.clip = GameAssets.Sound(KnockSound);
        SetupTools.SetField(avatar, "knockSound", knock);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(hostage, path);
        Object.DestroyImmediate(hostage);
        return prefab;
    }

    /// <summary>A thin man in worn clothes, barefoot. GuardBody makes him walk, and HostagePoses does everything else.</summary>
    private static HostagePoses BuildBody(GameObject hostage, Transform body, out Transform upper)
    {
        Material shirt = GuardBodyBuilder.Cloth("HostageShirt", ShirtColor);
        Material trousers = GuardBodyBuilder.Cloth("HostageTrousers", TrousersColor);
        Material skin = GuardBodyBuilder.Cloth("HostageSkin", SkinColor);

        upper = SetupTools.Child(body, "Upper Body").transform;
        upper.localPosition = Vector3.up * HipHeight;
        GuardBodyBuilder.Round(upper, "Torso", TaperBuilder.Build("HostageTorso", TorsoTop, TorsoBottom, TorsoLength), TorsoPlace, shirt)
            .transform.localScale = TorsoFlat;
        Transform head = SetupTools.Child(upper, "Head").transform;
        head.localPosition = Vector3.up * HeadHeight;
        PropBuilder.Shape(head, "Face", PrimitiveType.Sphere, Vector3.zero, Vector3.one * HeadSize, skin);
        PropBuilder.Shape(head, "Hair", PrimitiveType.Sphere, HairPlace, Vector3.one * HairSize, GuardBodyBuilder.Cloth("HostageHair", HairColor));
        Transform chest = SetupTools.Child(upper, "Between the Shoulders").transform;
        chest.localPosition = Vector3.up * ShoulderHeight;

        JointedLimb leftArm = Arm(upper, "Left Arm", -ShoulderWidth, shirt, skin);
        JointedLimb rightArm = Arm(upper, "Right Arm", ShoulderWidth, shirt, skin);
        JointedLimb leftLeg = Leg(body, "Left Leg", -HipWidth, trousers, skin);
        JointedLimb rightLeg = Leg(body, "Right Leg", HipWidth, trousers, skin);

        GuardBody walk = hostage.AddComponent<GuardBody>();
        SetupTools.SetField(walk, "leftLeg", leftLeg.Top);
        SetupTools.SetField(walk, "rightLeg", rightLeg.Top);
        SetupTools.SetField(walk, "freeArm", leftArm.Top);
        SetupTools.SetField(walk, "body", body);

        HostagePoses poses = hostage.AddComponent<HostagePoses>();
        SetupTools.SetField(poses, "upperBody", upper);
        SetupTools.SetField(poses, "head", head);
        SetupTools.SetField(poses, "chest", chest);
        SetLimb(poses, "leftArm", leftArm);
        SetLimb(poses, "rightArm", rightArm);
        SetLimb(poses, "leftLeg", leftLeg);
        SetLimb(poses, "rightLeg", rightLeg);
        return poses;
    }

    private static JointedLimb Arm(Transform upper, string name, float side, Material shirt, Material skin)
    {
        Transform shoulder = Part(upper, name, new Vector3(side, ShoulderHeight, 0f), "HostageUpperArm", ArmTop, Elbow, UpperArmLength, shirt);
        Transform elbow = Part(shoulder, "Elbow", Vector3.down * UpperArmLength, "HostageForearm", Elbow, Wrist, ForearmLength, shirt);
        Transform hand = SetupTools.Child(elbow, "Hand").transform;
        hand.localPosition = Vector3.down * ForearmLength;
        PropBuilder.Shape(hand, "Palm", PrimitiveType.Sphere, Vector3.zero, Vector3.one * HandSize, skin);
        return new JointedLimb(shoulder, elbow, hand);
    }

    private static JointedLimb Leg(Transform body, string name, float side, Material trousers, Material skin)
    {
        Transform hip = Part(body, name, new Vector3(side, HipHeight, 0f), "HostageThigh", ThighTop, Knee, ThighLength, trousers);
        Transform knee = Part(hip, "Knee", Vector3.down * ThighLength, "HostageShin", Knee, ShinBottom, ShinLength, trousers);
        Transform foot = SetupTools.Child(knee, "Foot").transform;
        foot.localPosition = Vector3.down * ShinLength;
        PropBuilder.Shape(foot, "Sole", PrimitiveType.Cube, FootPlace, FootSize, skin);
        return new JointedLimb(hip, knee, foot);
    }

    /// <summary>Half of an arm or a leg: a pivot at its top, a round part that hangs down from it, and a ball that fills the joint when it bends.</summary>
    private static Transform Part(Transform parent, string name, Vector3 top, string meshName, float topRadius, float bottomRadius, float length, Material material)
    {
        Transform pivot = SetupTools.Child(parent, name).transform;
        pivot.localPosition = top;
        GuardBodyBuilder.Round(pivot, "Limb", TaperBuilder.Build(meshName, topRadius, bottomRadius, length), Vector3.down * (length * Proportions.Half), material);
        PropBuilder.Shape(pivot, "Joint", PrimitiveType.Sphere, Vector3.zero, Vector3.one * (topRadius / Proportions.Half), material);
        return pivot;
    }

    private static void SetLimb(HostagePoses poses, string field, JointedLimb limb)
    {
        var fields = new SerializedObject(poses);
        SerializedProperty property = fields.FindProperty(field);
        property.FindPropertyRelative("top").objectReferenceValue = limb.Top;
        property.FindPropertyRelative("joint").objectReferenceValue = limb.Joint;
        property.FindPropertyRelative("end").objectReferenceValue = limb.End;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The same things the hero sees in his own hands, without the hands.</summary>
    private static void BuildThings(Transform body, HostagePoses poses)
    {
        Transform held = SetupTools.Child(body, "Held Things").transform;
        var kinds = (HeldThing[])Enum.GetValues(typeof(HeldThing));
        var things = new Object[kinds.Length];
        foreach (HeldThing kind in kinds)
        {
            // An open hand is not a thing, and the lever stays on the wall.
            if (kind == HeldThing.Empty || kind == HeldThing.Flat || kind == HeldThing.Lever)
            {
                continue;
            }
            Transform withHand = SmallThingsModel.Part(held, HeldPrefix + kind);
            Transform thing = withHand.Find(ThingName);
            thing.SetParent(held, true);
            thing.name = kind.ToString();
            thing.gameObject.SetActive(false);
            Object.DestroyImmediate(withHand.gameObject);
            things[(int)kind] = thing.gameObject;
        }
        SetupTools.SetArray(poses, "things", things);
        SetupTools.SetField(poses, "held", held);
        SetupTools.SetVector(poses, "rightGrip", RightGrip);
        SetupTools.SetVector(poses, "leftGrip", LeftGrip);
    }

    private static Light BuildLamp(Transform upper)
    {
        Light lamp = SetupTools.Child(upper, "Lamp Light").AddComponent<Light>();
        lamp.transform.localPosition = LampPlace;
        lamp.type = LightType.Point;
        lamp.color = LampColor;
        lamp.range = LampRange;
        lamp.intensity = LampIntensity;
        lamp.enabled = false;
        return lamp;
    }

    private static HostageSounds BuildSounds(GameObject hostage, HostagePoses poses)
    {
        GameObject place = SetupTools.Child(hostage.transform, "Sounds");
        place.transform.localPosition = Vector3.up * SoundsHeight;
        AudioSource source = AddSource(place);
        source.minDistance = FullVolumeWithin;
        source.maxDistance = WorkIsHeardWithin;
        HostageSounds sounds = place.AddComponent<HostageSounds>();
        SetupTools.SetField(sounds, "poses", poses);
        SetupTools.SetField(sounds, "source", source);
        LevelSoundBuilder.SetSounds(sounds, "earth", StrokeVolume, StrokeChange, "DigScrape1", "DigScrape2", "DigScrape3", "DigScrape4", "DigScrape5", "DigScrape6");
        LevelSoundBuilder.SetSounds(sounds, "stone", StrokeVolume, StrokeChange, "DigKnock1", "DigKnock2", "DigKnock3");
        LevelSoundBuilder.SetSounds(sounds, "touch", TouchVolume, 0f, "CrateTouch");
        return sounds;
    }

    private static AudioSource AddSource(GameObject place)
    {
        AudioSource source = place.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = SoundIn3D;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        return source;
    }
}
