using System;
using UnityEngine;

/// <summary>
/// What the body of the other hostage does besides walking: he crawls on his hands and knees, digs with the spade, reaches for a thing,
/// prays, and eats what is in his hand. It only shows what he is told (Act), and knows nothing about the network.
/// It runs after GuardBody, which makes him walk, and changes what the pose needs.
/// </summary>
public class HostagePoses : MonoBehaviour
{
    // ---- how fast the body and the hands follow a change: the part of the way that is left which they go every second
    private const float BodySpeed = 7f;
    private const float HandSpeed = 11f;

    // ---- how far his back leans forward, in degrees
    private const float CrawlLean = 78f;
    private const float KneelLean = 56f;
    private const float DigLean = 16f;
    private const float PrayLean = 10f;
    // His head keeps looking forward: this part of the lean is taken back at the neck. In a prayer he bows it.
    private const float HeadStaysUp = 0.85f;
    private const float PrayBow = 28f;

    // ---- on his hands and knees. Places are in meters from between his feet
    private static readonly Vector3 LowHip = new Vector3(0f, 0.46f, -0.22f);
    private const float ShinOnTheFloor = 90f;
    private const float FootBehind = 80f;
    private const float CrawlStride = 1.1f;
    private const float KneeSwing = 17f;
    private static readonly Vector3 HandOnTheFloor = new Vector3(0.19f, 0.05f, 0.36f);
    private const float HandStep = 0.12f;
    private const float HandLift = 0.07f;

    // ---- where the hands are, in meters from between his shoulders: x to the side, y up, z forward
    private static readonly Vector3 HoldPlace = new Vector3(0.19f, -0.25f, 0.33f);
    private static readonly Vector3 ReachPlace = new Vector3(0.12f, -0.08f, 0.48f);
    private static readonly Vector3 PrayPlace = new Vector3(0.035f, -0.16f, 0.27f);
    private static readonly Vector3 SpadePlace = new Vector3(-0.02f, -0.24f, 0.34f);
    // The mouth, from the middle of his head.
    private static readonly Vector3 MouthPlace = new Vector3(0.01f, -0.07f, 0.17f);
    // Hands that work on a thing move a little: how far, in meters, and how many times in a second.
    private const float WorkMoves = 0.035f;
    private const float WorkSpeed = 0.9f;
    // A stroke moves the spade more than the hero himself sees it move, so it is clear from the side.
    private const float StrikeForward = 0.2f;
    private const float StrikeDown = 0.05f;

    // ---- the way the elbows go, and how much they are bent when the arms hang, in degrees
    private static readonly Vector3 ElbowsGo = new Vector3(0.55f, -1f, -0.45f);
    private const float ElbowRest = -14f;
    // The bottle turns over his mouth, in degrees.
    private const float DrinkTurn = -100f;

    [Header("His body")]
    [SerializeField] private Transform upperBody;
    [SerializeField] private Transform head;

    [Tooltip("Between his shoulders")]
    [SerializeField] private Transform chest;

    [SerializeField] private JointedLimb leftArm;
    [SerializeField] private JointedLimb rightArm;
    [SerializeField] private JointedLimb leftLeg;
    [SerializeField] private JointedLimb rightLeg;

    [Header("What he holds")]
    [Tooltip("The things, in the order of HeldThing. Empty for what is not a thing")]
    [SerializeField] private GameObject[] things = new GameObject[0];

    [Tooltip("The object that all of them are under")]
    [SerializeField] private Transform held;

    [Tooltip("Where the two hands are on the spade, in meters from its middle")]
    [SerializeField] private Vector3 rightGrip;
    [SerializeField] private Vector3 leftGrip;

    private Vector3 standingHip;
    private float hipSide;
    private float low;
    private float lean;
    private float bow;
    private Vector3 lastPlace;
    private float crawled;
    private float lastStroke;

    // Where the hands are now, as seen from his feet, and how much each of them is busy, from 0 (it hangs) to 1.
    private Vector3 rightHand;
    private Vector3 leftHand;
    private float rightIsBusy;
    private float leftIsBusy;

    /// <summary>What he does now.</summary>
    public HostageAct Act { get; set; }

    /// <summary>Raised at the moment his spade hits, with what he works on.</summary>
    public event Action<HostageWork> StrokeLanded;

    private bool HasFreeHands => Act.Holds == HeldThing.Empty || Act.Holds == HeldThing.Flat;
    private bool HasSpade => Act.Holds == HeldThing.Spade;

    private void Awake()
    {
        standingHip = upperBody.localPosition;
        hipSide = rightLeg.Top.localPosition.x;
        lastPlace = transform.position;
    }

    // After GuardBody moved the legs and the left arm in this frame.
    private void LateUpdate()
    {
        float moved = (transform.position - lastPlace).magnitude;
        lastPlace = transform.position;
        crawled = Mathf.Repeat(crawled + moved / CrawlStride, 1f);
        float step = Waves.Sine(crawled);

        MoveBody(step);
        ShowThing();
        MoveHands(step);
        Strike();
    }

    private void MoveBody(float step)
    {
        low = Follow(low, Act.IsLow ? 1f : 0f, BodySpeed);
        lean = Follow(lean, LeanNow(), BodySpeed);
        bow = Follow(bow, Act.Work == HostageWork.Prays ? PrayBow : 0f, BodySpeed);

        Vector3 hip = Vector3.Lerp(standingHip, LowHip, low);
        upperBody.localPosition = hip;
        upperBody.localRotation = Quaternion.Euler(lean, 0f, 0f);
        head.localRotation = Quaternion.Euler(bow - lean * HeadStaysUp, 0f, 0f);
        PlaceLeg(leftLeg, hip, -hipSide, step);
        PlaceLeg(rightLeg, hip, hipSide, -step);
    }

    private float LeanNow()
    {
        if (Act.IsLow)
        {
            return Act.Strikes || Act.Work == HostageWork.Reaches ? KneelLean : CrawlLean;
        }
        return Act.Strikes ? DigLean : Act.Work == HostageWork.Prays ? PrayLean : 0f;
    }

    /// <summary>GuardBody already turned the leg for walking. Down on his knees the thigh stands on the knee, and the rest lies behind it.</summary>
    private void PlaceLeg(JointedLimb leg, Vector3 hip, float side, float step)
    {
        leg.Top.localPosition = hip + Vector3.right * side;
        leg.Top.localRotation = Quaternion.Slerp(leg.Top.localRotation, Quaternion.Euler(step * KneeSwing, 0f, 0f), low);
        // The shin stays on the floor while the thigh swings over it.
        leg.Joint.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(ShinOnTheFloor - step * KneeSwing, 0f, 0f), low);
        leg.End.localRotation = Quaternion.Euler(FootBehind * low, 0f, 0f);
    }

    private void ShowThing()
    {
        for (int i = 0; i < things.Length; i++)
        {
            if (things[i] != null)
            {
                things[i].SetActive(i == (int)Act.Holds);
            }
        }
    }

    private void MoveHands(float step)
    {
        // GuardBody swings only the left arm. The right one goes the other way.
        rightArm.Top.localRotation = Quaternion.Inverse(leftArm.Top.localRotation);
        leftArm.Joint.localRotation = rightArm.Joint.localRotation = Quaternion.Euler(ElbowRest, 0f, 0f);

        bool worksByHand = Act.Work == HostageWork.Reaches || Act.Work == HostageWork.Prays;
        float part = SpadeStroke.PartAt(Time.time);
        float strike = Act.Strikes ? SpadeStroke.Strike(part) : 0f;
        HandPose spade = HandMotion.Spade(1f, strike, Act.Strikes ? SpadeStroke.Twist(part) : 0f);
        // From between his shoulders, as seen from his feet.
        Vector3 shoulders = transform.InverseTransformPoint(chest.position);
        Vector3 spadeMoves = new Vector3(0f, -StrikeDown, StrikeForward) * strike;

        rightHand = Vector3.Lerp(rightHand, RightGoal(shoulders, step, worksByHand, spade.Turn), HandSpeed * Time.deltaTime);
        leftHand = Vector3.Lerp(leftHand, LeftGoal(shoulders, step, worksByHand, spade.Turn), HandSpeed * Time.deltaTime);
        rightIsBusy = Follow(rightIsBusy, Act.IsLow || !HasFreeHands || worksByHand ? 1f : 0f, HandSpeed);
        leftIsBusy = Follow(leftIsBusy, Act.IsLow || HasSpade || worksByHand ? 1f : 0f, HandSpeed);

        Vector3 moves = HasSpade ? spadeMoves : Vector3.zero;
        Bend(rightArm, rightHand + moves, 1f, rightIsBusy);
        Bend(leftArm, leftHand + moves, -1f, leftIsBusy);

        if (HasSpade)
        {
            held.SetPositionAndRotation(rightArm.End.position - transform.rotation * (spade.Turn * rightGrip), transform.rotation * spade.Turn);
        }
        else
        {
            float drinks = Act.Holds == HeldThing.Water ? MealMotion.Raised(Act.MealPart) : 0f;
            held.SetPositionAndRotation(rightArm.End.position, transform.rotation * Quaternion.Euler(DrinkTurn * drinks, 0f, 0f));
        }
    }

    private Vector3 RightGoal(Vector3 shoulders, float step, bool worksByHand, Quaternion spadeTurn)
    {
        if (HasSpade)
        {
            return shoulders + SpadePlace + spadeTurn * rightGrip;
        }
        if (Act.MealPart > 0f)
        {
            Vector3 mouth = transform.InverseTransformPoint(head.position) + MouthPlace;
            return Vector3.Lerp(shoulders + HoldPlace, mouth, MealMotion.Raised(Act.MealPart));
        }
        if (worksByHand)
        {
            return shoulders + WorkPlace(1f);
        }
        return HasFreeHands && Act.IsLow ? FloorPlace(1f, step) : shoulders + HoldPlace;
    }

    private Vector3 LeftGoal(Vector3 shoulders, float step, bool worksByHand, Quaternion spadeTurn)
    {
        if (HasSpade)
        {
            return shoulders + SpadePlace + spadeTurn * leftGrip;
        }
        return worksByHand ? shoulders + WorkPlace(-1f) : FloorPlace(-1f, -step);
    }

    /// <summary>A hand that reaches for a thing, and moves on it. In a prayer the two hands are together and don't move. side is 1 for the right hand and -1 for the left.</summary>
    private Vector3 WorkPlace(float side)
    {
        bool prays = Act.Work == HostageWork.Prays;
        Vector3 place = prays ? PrayPlace : ReachPlace;
        place.x *= side;
        return prays ? place : place + Vector3.up * (side * WorkMoves * Waves.Sine(Time.time * WorkSpeed));
    }

    /// <summary>A hand on the floor. The one that goes forward is lifted, and the other one carries him.</summary>
    private static Vector3 FloorPlace(float side, float step)
    {
        return new Vector3(HandOnTheFloor.x * side, HandOnTheFloor.y + Mathf.Max(0f, step) * HandLift, HandOnTheFloor.z + step * HandStep);
    }

    private void Bend(JointedLimb arm, Vector3 hand, float side, float part)
    {
        var elbow = new Vector3(ElbowsGo.x * side, ElbowsGo.y, ElbowsGo.z);
        arm.Reach(transform.TransformPoint(hand), transform.TransformDirection(elbow), part);
    }

    private void Strike()
    {
        float part = SpadeStroke.PartAt(Time.time);
        if (Act.Strikes && SpadeStroke.Landed(lastStroke, part))
        {
            StrokeLanded?.Invoke(Act.Work);
        }
        lastStroke = part;
    }

    private static float Follow(float now, float wanted, float speed)
    {
        return Mathf.Lerp(now, wanted, speed * Time.deltaTime);
    }
}
