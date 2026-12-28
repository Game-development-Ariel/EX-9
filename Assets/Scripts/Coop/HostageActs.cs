using Fusion;
using UnityEngine;

/// <summary>
/// Sends what a hostage does: he crawls, digs, moves stones, reaches for a thing, prays, eats, and what is in his hand.
/// On the computer of the other player it gives all of this to the body (HostagePoses), and the earth and the stones follow the parts he did.
/// </summary>
public class HostageActs : NetworkBehaviour
{
    [Tooltip("The body the other player sees")]
    [SerializeField] private HostagePoses poses;

    [Tooltip("Seconds the hand reaches for a thing that is used with one press")]
    [SerializeField] private float reachSeconds = 0.6f;

    [Networked] private NetworkBool IsLow { get; set; }
    [Networked] private HostageWork Work { get; set; }
    [Networked] private HeldThing Holds { get; set; }
    [Networked] private float MealPart { get; set; }

    /// <summary>How many meters are dug on his computer. DigPart is about the meter after them.</summary>
    [Networked] public int MetersDug { get; private set; }

    /// <summary>The part of the next meter that is dug on his computer, from 0 to 1.</summary>
    [Networked] public float DigPart { get; private set; }

    /// <summary>The part of the stones in the wall that he moved, from 0 to 1. 0 when nothing closes the way.</summary>
    [Networked] public float StonesPart { get; private set; }

    /// <summary>True while his work or his lamp gives him away to a guard who is close to the tunnel.</summary>
    [Networked] public NetworkBool IsNoticedInTheTunnel { get; private set; }

    /// <summary>True while he moves the stones in the wall.</summary>
    public bool IsMovingStones => Work == HostageWork.MovesStones;

    /// <summary>True while he digs the earth right now.</summary>
    public bool IsDigging => Work == HostageWork.DigsEarth;

    // The hero of this player's scene. Only the owner uses these.
    private Interactor[] workers = new Interactor[0];
    private HeroHands hands;
    private MealInHand meals;
    private HeadBob head;
    private DigSite site;
    private HiddenWay way;
    private GuardHearing hearing;
    private float reachesUntil;

    public override void Spawned()
    {
        // The owner doesn't see his own body, so it has nothing to do there.
        poses.enabled = !HasStateAuthority;
        if (!HasStateAuthority)
        {
            return;
        }
        workers = FindObjectsByType<Interactor>(FindObjectsSortMode.None);
        foreach (Interactor worker in workers)
        {
            worker.UsedThing += Reach;
        }
        hands = FindAnyObjectByType<HeroHands>();
        meals = FindAnyObjectByType<MealInHand>();
        head = FindAnyObjectByType<HeadBob>();
        site = FindAnyObjectByType<DigSite>();
        way = FindAnyObjectByType<HiddenWay>();
        hearing = FindAnyObjectByType<GuardHearing>();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        foreach (Interactor worker in workers)
        {
            // The level itself may be closing, and the hero is gone.
            if (worker != null)
            {
                worker.UsedThing -= Reach;
            }
        }
    }

    // Fusion calls this many times a second, only for the owner. What is written here is sent to the other player.
    public override void FixedUpdateNetwork()
    {
        IsLow = head.IsLow;
        Work = WorkNow();
        Holds = hands.Shown;
        MealPart = meals.IsEating ? meals.Part : 0f;
        MetersDug = site.MetersDug;
        DigPart = site.CurrentBlock != null ? site.CurrentBlock.Dig.Progress : 0f;
        StonesPart = way.StonesToMove.Progress;
        IsNoticedInTheTunnel = hearing.GivesHimAway;
    }

    // Fusion calls this every frame, on both computers.
    public override void Render()
    {
        if (!HasStateAuthority)
        {
            poses.Act = new HostageAct { IsLow = IsLow, Work = Work, Holds = Holds, MealPart = MealPart };
        }
    }

    private void Reach()
    {
        reachesUntil = Time.time + reachSeconds;
    }

    private HostageWork WorkNow()
    {
        foreach (Interactor worker in workers)
        {
            if (worker.IsWorking)
            {
                return KindOf(worker.Current);
            }
        }
        return Time.time < reachesUntil ? HostageWork.Reaches : HostageWork.None;
    }

    private HostageWork KindOf(Interactable thing)
    {
        if (thing == way.StonesToMove)
        {
            return HostageWork.MovesStones;
        }
        if (thing.HandWork == HandWork.Spade)
        {
            return HostageWork.DigsEarth;
        }
        return thing.TryGetComponent(out QuietPlace _) ? HostageWork.Prays : HostageWork.Reaches;
    }
}
