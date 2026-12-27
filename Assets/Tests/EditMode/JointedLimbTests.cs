using NUnit.Framework;
using UnityEngine;

/// <summary>Tests of an arm with an elbow: its hand gets to the place it reaches for, and never comes off the arm.</summary>
public class JointedLimbTests
{
    private const float PartLength = 0.3f;
    private const float CloseEnough = 0.001f;
    // The arm is never completely straight, so it ends a little before its full length.
    private const float NearlyStraight = 0.01f;

    private GameObject shoulder;
    private JointedLimb arm;

    [SetUp]
    public void BuildAnArm()
    {
        shoulder = new GameObject("Shoulder");
        Transform elbow = new GameObject("Elbow").transform;
        elbow.SetParent(shoulder.transform);
        elbow.localPosition = Vector3.down * PartLength;
        Transform hand = new GameObject("Hand").transform;
        hand.SetParent(elbow);
        hand.localPosition = Vector3.down * PartLength;
        arm = new JointedLimb(shoulder.transform, elbow, hand);
    }

    [TearDown]
    public void RemoveIt()
    {
        Object.DestroyImmediate(shoulder);
    }

    [Test]
    public void TheHandGetsToThePlace()
    {
        var place = new Vector3(0.1f, -0.2f, 0.35f);
        arm.Reach(place, Vector3.down, 1f);
        Assert.Less(Vector3.Distance(place, arm.End.position), CloseEnough);
    }

    [Test]
    public void TheElbowGoesToTheSideItIsToldTo()
    {
        var place = new Vector3(0f, 0f, 0.4f);
        arm.Reach(place, Vector3.down, 1f);
        Assert.Less(arm.Joint.position.y, 0f);
        arm.Reach(place, Vector3.up, 1f);
        Assert.Greater(arm.Joint.position.y, 0f);
    }

    [Test]
    public void APlaceTooFarIsPointedAt()
    {
        arm.Reach(Vector3.forward, Vector3.down, 1f);
        Assert.AreEqual(PartLength + PartLength, arm.End.position.z, NearlyStraight);
    }

    [Test]
    public void ANotBusyArmStaysAsItWas()
    {
        Vector3 before = arm.End.position;
        arm.Reach(Vector3.forward, Vector3.down, 0f);
        Assert.Less(Vector3.Distance(before, arm.End.position), CloseEnough);
    }
}
