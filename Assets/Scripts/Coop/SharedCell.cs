using Fusion;
using UnityEngine;

/// <summary>
/// One cell for two hostages: one door, and one hole in the wall with one blanket. What one of them opens or covers changes for the other too,
/// and so does a hole that a guard closed. The computer that owns this object has the true state, and the other one asks it for every change.
/// </summary>
public class SharedCell : NetworkBehaviour
{
    [Tooltip("Raised when the hostage of this computer is caught. What happened to the hole is part of that story then")]
    [SerializeField] private GameEvent playerCaught;

    [SerializeField] private string thoughtWhenClosed = "They found the shaft and closed it with stones.";
    [SerializeField] private float thoughtSeconds = 5f;

    [Tooltip("Seconds after a catch in which the story of the catch stays on the screen, and not the thought above")]
    [SerializeField] private float secondsOfTheCatch = 9f;

    [Tooltip("Seconds after a change here in which the true state is not followed, so the change is not undone before it gets there")]
    [SerializeField] private float quietSeconds = 1.5f;

    // The true state. A player who joins late starts from it.
    [Networked] private NetworkBool DoorIsOpen { get; set; }
    [Networked] private WayState Way { get; set; }
    [Networked] private NetworkBool WayIsCovered { get; set; }

    private Door door;
    private HiddenWay way;
    private ThoughtLine thoughts;

    // The state the other computer already knows about. What is different from it was changed here.
    private bool knownDoor;
    private WayState knownWay;
    private bool knownCover;
    private float quietUntil;
    private float caughtUntil;

    private bool HasChangedHere => door.IsOpen != knownDoor || way.State != knownWay || way.IsCovered != knownCover;

    private bool IsDifferentThere => door.IsOpen != DoorIsOpen || way.State != Way || way.IsCovered != WayIsCovered;

    private void OnEnable()
    {
        playerCaught.Subscribe(RememberCatch);
    }

    private void OnDisable()
    {
        playerCaught.Unsubscribe(RememberCatch);
    }

    private void RememberCatch()
    {
        caughtUntil = Time.time + secondsOfTheCatch;
    }

    public override void Spawned()
    {
        door = FindAnyObjectByType<Door>();
        way = FindAnyObjectByType<HiddenWay>();
        thoughts = FindAnyObjectByType<ThoughtLine>();
        if (!HasStateAuthority)
        {
            FollowTheOwner();
        }
        Remember();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (way != null)
        {
            way.MovedByOther = 0f;
            way.HeroIsBehind = false;
        }
    }

    // Fusion calls this many times a second, only on the computer that owns this object.
    public override void FixedUpdateNetwork()
    {
        DoorIsOpen = door.IsOpen;
        Way = way.State;
        WayIsCovered = way.IsCovered;
    }

    // Fusion calls this every frame, on both computers.
    public override void Render()
    {
        HostageAvatar other = HostageAvatar.Other;
        way.MovedByOther = other != null ? other.Acts.StonesPart : 0f;
        way.HeroIsBehind = HostageAvatar.Mine != null && HostageAvatar.Mine.IsBehindTheWall;
        if (HasStateAuthority)
        {
            Remember();
        }
        else if (HasChangedHere)
        {
            TellTheOwner();
            Remember();
            quietUntil = Time.time + quietSeconds;
        }
        else if (Time.time >= quietUntil && IsDifferentThere)
        {
            bool isTouched = door.IsOpen != DoorIsOpen || way.IsCovered != WayIsCovered;
            bool closes = Way == WayState.Sealed && way.State != WayState.Sealed;
            FollowTheOwner();
            Remember();
            if (closes)
            {
                ThinkOfTheClosedHole();
            }
            else if (isTouched)
            {
                SoundOfTheOther();
            }
        }
    }

    private void Remember()
    {
        knownDoor = door.IsOpen;
        knownWay = way.State;
        knownCover = way.IsCovered;
    }

    private void FollowTheOwner()
    {
        if (DoorIsOpen && !door.IsOpen)
        {
            door.Follow();
        }
        if (way.State != Way || way.IsCovered != WayIsCovered)
        {
            way.Follow(Way, WayIsCovered);
        }
    }

    private void TellTheOwner()
    {
        if (door.IsOpen != knownDoor)
        {
            DoorOpenedRpc();
        }
        if (way.State != knownWay || way.IsCovered != knownCover)
        {
            WayChangedRpc(knownWay, way.State, way.IsCovered);
        }
    }

    private void ThinkOfTheClosedHole()
    {
        if (Time.time >= caughtUntil)
        {
            thoughts.Show(thoughtWhenClosed, thoughtSeconds);
        }
    }

    private static void SoundOfTheOther()
    {
        if (HostageAvatar.Other != null)
        {
            HostageAvatar.Other.Sounds.Touch();
        }
    }

    // ---------------------------------------------------------------- messages to the computer that owns the state

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void DoorOpenedRpc()
    {
        if (!door.IsOpen)
        {
            door.Follow();
            SoundOfTheOther();
        }
    }

    // before is what the sender saw before the change. When a guard closed the hole meanwhile, the change is about a hole that is not there any more.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void WayChangedRpc(WayState before, WayState now, NetworkBool isCovered)
    {
        if (way.State == before)
        {
            way.Follow(now, isCovered);
            SoundOfTheOther();
        }
    }
}
