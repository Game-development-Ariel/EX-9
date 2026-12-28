using System;
using UnityEngine;

/// <summary>
/// The way out through the wall of the cell. It starts as loose stones. With a tool he moves them (hold the action key),
/// and then the shaft is open. A blanket hides the hole, or the first loose stones, and he hangs it and lifts it himself,
/// from the cell or from inside the shaft. When a guard finds the hole he closes it with stones, and it can be opened again.
/// It only knows the state of the wall. What the guards think about it is in WallWatch.
/// </summary>
public class HiddenWay : MonoBehaviour
{
    [Tooltip("Moving the stones: the action key is held on it")]
    [SerializeField] private Interactable stonesToMove;

    [Tooltip("The blanket: its own key is held on it")]
    [SerializeField] private Interactable blanketToMove;

    [Header("What closes the way")]
    [Tooltip("The stones that close the way, with the box that stops the hero. How they look is in LooseStones")]
    [SerializeField] private GameObject stones;

    [Tooltip("The box that stops the hero and the guards' eyes while the blanket hides the way. How the blanket looks is in SlidingBlanket")]
    [SerializeField] private GameObject blanket;

    [Header("How long")]
    [Tooltip("Seconds to hang the blanket")]
    [SerializeField] private float secondsToCover = 1.5f;

    [Tooltip("Seconds to hide the first loose stones with it, before the way is open")]
    [SerializeField] private float secondsToHideStones = 1f;

    [Tooltip("Seconds to push it aside")]
    [SerializeField] private float secondsToUncover = 0.6f;

    [Tooltip("Seconds to move the stones a guard put back")]
    [SerializeField] private float secondsToReopen = 8f;

    [Header("When two play")]
    [Tooltip("How far the place behind the stones is from the place in front of them, in meters: two tiles")]
    [SerializeField] private float behindTheStones = 3f;

    [Header("The words next to the keys")]
    [SerializeField] private string promptToCover = "hide it with the blanket";
    [SerializeField] private string promptToUncover = "push the blanket aside";
    [SerializeField] private string promptToReopen = "clear the stones again";

    [Header("The start of the day")]
    [Tooltip("True on the days after he opened it: the way is open, and the blanket hides it")]
    [SerializeField] private bool startsOpen;

    /// <summary>Raised when the hero opened the way, the first time and after a guard closed it.</summary>
    public event Action Opened;

    /// <summary>Raised when he hid it with the blanket. True when it is the open way, and false for stones he only began to move.</summary>
    public event Action<bool> Covered;

    /// <summary>Raised when a guard put the stones back. True when the way was open, and false for stones that were only moved a little.</summary>
    public event Action<bool> ClosedByGuard;

    /// <summary>What closes the way now.</summary>
    public WayState State { get; private set; } = WayState.Stones;

    public bool IsCovered { get; private set; }

    /// <summary>True when he can crawl in right now.</summary>
    public bool IsOpen => State == WayState.Open && !IsCovered;

    /// <summary>True from the first time the way was open, also after a guard closed it.</summary>
    public bool WasFound => State != WayState.Stones;

    /// <summary>The part of the stones that he already moved, from 0 to 1. 0 again after a guard put them back.</summary>
    public float MovedPart => State == WayState.Open ? 1f : Mathf.Max(stonesToMove.Progress, MovedByOther);

    /// <summary>When two play: the part of the stones that the other hostage already moved, from 0 to 1. It is only seen here.</summary>
    public float MovedByOther { get; set; }

    /// <summary>
    /// When two play, a guard can close the hole because of one of them while the other is in the tunnel.
    /// True while the hero is behind the wall: then he clears the stones from that side.
    /// </summary>
    public bool HeroIsBehind
    {
        set => stonesToMove.StandShift = value ? -transform.forward * behindTheStones : Vector3.zero;
    }

    /// <summary>True while he moves stones. It is heard, and whoever sees it understands.</summary>
    public bool IsBeingWorked => stonesToMove.IsBeingHeld;

    /// <summary>The stones, which he moves with the action key.</summary>
    public Interactable StonesToMove => stonesToMove;

    /// <summary>True when stones were moved, the way is not open yet, and nothing hides them.</summary>
    public bool ShowsLooseStones => HasLooseStones && !IsCovered;

    /// <summary>True while his hands move the blanket. It is quiet, but whoever sees it understands.</summary>
    public bool IsBlanketMoved => blanketToMove.IsBeingHeld;

    /// <summary>True when a guard who looks at the wall sees that somebody touched it.</summary>
    public bool LeavesSign => !IsCovered && (State == WayState.Open || HasLooseStones);

    /// <summary>The place a guard has to see to notice the hole: just in front of the wall.</summary>
    public Vector3 SignPlace => blanketToMove.transform.position;

    private bool HasLooseStones => State == WayState.Stones && stonesToMove.Progress > 0f;

    /// <summary>True when a place is behind the wall, on the shaft's side.</summary>
    public bool IsPastTheWay(Vector3 place)
    {
        // This object faces the cell, so what is behind it is the shaft and the part that fell in.
        return Vector3.Dot(place - transform.position, transform.forward) < 0f;
    }

    private void Awake()
    {
        blanketToMove.Memory = WorkMemory.LostWhenReleased;
        if (startsOpen)
        {
            State = WayState.Open;
            IsCovered = true;
            stonesToMove.enabled = false;
        }
    }

    private void OnEnable()
    {
        stonesToMove.Used += Open;
        blanketToMove.Used += MoveBlanket;
    }

    private void OnDisable()
    {
        stonesToMove.Used -= Open;
        blanketToMove.Used -= MoveBlanket;
    }

    private void Start()
    {
        Show();
    }

    private void Update()
    {
        if (IsCovered && IsBeingWorked)
        {
            // He can't move stones through the blanket, so starting again pushes it aside.
            IsCovered = false;
        }
        Show();
    }

    /// <summary>A guard found the hole: he closes it. What was only loosened is put back.</summary>
    public void CloseByGuard()
    {
        bool wasOpen = State == WayState.Open;
        bool wasTouched = wasOpen || ShowsLooseStones;
        if (wasOpen)
        {
            Seal();
        }
        stonesToMove.Forget();
        IsCovered = false;
        Show();
        if (wasTouched)
        {
            ClosedByGuard?.Invoke(wasOpen);
        }
    }

    /// <summary>A guard lifts the blanket to look behind it.</summary>
    public void LiftBlanket()
    {
        IsCovered = false;
        Show();
    }

    /// <summary>When two play: the other hostage, or a guard on his computer, changed the wall, and here it changes the same way.</summary>
    public void Follow(WayState now, bool isCovered)
    {
        bool opens = now == WayState.Open && State != WayState.Open;
        if (now == WayState.Sealed && State != WayState.Sealed)
        {
            Seal();
            stonesToMove.Forget();
        }
        else if (opens)
        {
            State = WayState.Open;
            stonesToMove.Forget();
            stonesToMove.enabled = false;
        }
        IsCovered = isCovered;
        Show();
        if (opens)
        {
            Opened?.Invoke();
        }
    }

    private void Seal()
    {
        State = WayState.Sealed;
        // The second time the work is lost when he walks away from it.
        stonesToMove.Memory = WorkMemory.LostWhenHeLeaves;
        stonesToMove.HoldSeconds = secondsToReopen;
        stonesToMove.Prompt = promptToReopen;
        stonesToMove.enabled = true;
    }

    private void Open()
    {
        State = WayState.Open;
        IsCovered = false;
        Show();
        Opened?.Invoke();
    }

    private void MoveBlanket()
    {
        IsCovered = !IsCovered;
        Show();
        if (IsCovered)
        {
            Covered?.Invoke(State == WayState.Open);
        }
    }

    private void Show()
    {
        stones.SetActive(State != WayState.Open);
        blanket.SetActive(IsCovered);
        // From loose stones he pushes the blanket away with the work itself, so its key only hides them.
        blanketToMove.enabled = State == WayState.Open || ShowsLooseStones;
        // He hides loose stones from wherever he moves them. The open way he hides from next to it.
        blanketToMove.ReachedLike = HasLooseStones ? stonesToMove : null;
        blanketToMove.Prompt = IsCovered ? promptToUncover : promptToCover;
        blanketToMove.HoldSeconds = IsCovered ? secondsToUncover : State == WayState.Open ? secondsToCover : secondsToHideStones;
    }
}
