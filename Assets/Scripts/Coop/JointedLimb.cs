using System;
using UnityEngine;

/// <summary>
/// An arm or a leg with a joint in its middle (the elbow or the knee). Both parts hang down from their pivots.
/// It can be put so its end, the hand, is at a place in the world.
/// </summary>
[Serializable]
public class JointedLimb
{
    // An arm is never stretched completely, so the elbow always knows to which side it bends. In meters.
    private const float NeverStraight = 0.005f;

    [Tooltip("The shoulder or the hip")]
    [SerializeField] private Transform top;

    [Tooltip("The elbow or the knee. A child of the top")]
    [SerializeField] private Transform joint;

    [Tooltip("The hand or the foot. A child of the joint")]
    [SerializeField] private Transform end;

    public JointedLimb(Transform top, Transform joint, Transform end)
    {
        this.top = top;
        this.joint = joint;
        this.end = end;
    }

    public Transform Top => top;
    public Transform Joint => joint;
    public Transform End => end;

    /// <summary>
    /// Brings the end to this place, or as close as it reaches. bendsToward is the way the joint goes, in the world.
    /// part is how much of it is done: 0 leaves the limb as it is now, and 1 puts the end at the place.
    /// </summary>
    public void Reach(Vector3 place, Vector3 bendsToward, float part)
    {
        Quaternion topBefore = top.rotation;
        Quaternion jointBefore = joint.localRotation;
        float first = joint.localPosition.magnitude;
        float second = end.localPosition.magnitude;
        Vector3 way = place - top.position;
        float distance = Mathf.Clamp(way.magnitude, Mathf.Abs(first - second) + NeverStraight, first + second - NeverStraight);

        // The three sides of the triangle are known, so the angle at the top is too (the law of cosines).
        float cosine = (first * first + distance * distance - second * second) / (2f * first * distance);
        float angle = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f)) * Mathf.Rad2Deg;
        Vector3 toJoint = Quaternion.AngleAxis(angle, Vector3.Cross(way, bendsToward).normalized) * way.normalized;
        top.rotation = Quaternion.FromToRotation(Vector3.down, toJoint);
        Vector3 fromJoint = top.position + way.normalized * distance - joint.position;
        joint.rotation = Quaternion.FromToRotation(Vector3.down, fromJoint);

        top.rotation = Quaternion.Slerp(topBefore, top.rotation, part);
        joint.localRotation = Quaternion.Slerp(jointBefore, joint.localRotation, part);
    }
}
