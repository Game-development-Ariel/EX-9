using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// One hostage as the two players see him. The player who owns him plays with the hero of his own scene as always,
/// and this object follows that hero and tells the other player where he is and whether his lamp is lit.
/// For the other player it is the body he sees in the tunnel. The place and the turn are sent by the NetworkTransform beside it.
/// </summary>
public class HostageAvatar : NetworkBehaviour
{
    [Tooltip("The body the other player sees. The owner doesn't see his own body")]
    [SerializeField] private GameObject body;

    [Tooltip("The light of his lamp, as the other player sees it")]
    [SerializeField] private Light lampLight;

    [Tooltip("What he does with his hands and his body, beside where he is")]
    [SerializeField] private HostageActs acts;

    [SerializeField] private HostageSounds sounds;

    [Tooltip("The lamps of the rooms light his body with it")]
    [SerializeField] private LitByRoom roomLight;

    [Header("A knock on the wall, to warn the other hostage")]
    [SerializeField] private InputAction knockAction = new InputAction(type: InputActionType.Button);

    [Tooltip("The sound of the knock. It comes from where he stands")]
    [SerializeField] private AudioSource knockSound;

    [Tooltip("How far a knock is heard, in meters")]
    [SerializeField] private float knockRange = 14f;

    [Tooltip("Seconds between one knock and the next")]
    [SerializeField] private float secondsBetweenKnocks = 1f;

    [SerializeField] private string thoughtWhenHeard = "A knock on the wall. He is warning me.";
    [SerializeField] private float thoughtSeconds = 4f;

    /// <summary>True while the lamp in his hand is lit.</summary>
    [Networked] public NetworkBool LampIsLit { get; set; }

    /// <summary>True while he is in his cell, where a prisoner should be.</summary>
    [Networked] public NetworkBool IsInCell { get; set; }

    /// <summary>True while he is behind the wall of the cell: in the shaft or in the tunnel he digs.</summary>
    [Networked] public NetworkBool IsBehindTheWall { get; set; }

    /// <summary>What he does now.</summary>
    public HostageActs Acts => acts;

    /// <summary>What is heard from where he stands.</summary>
    public HostageSounds Sounds => sounds;

    // The hero of this player's scene, his lamp and his cell. Only the owner uses them.
    private Transform hero;
    private Lamp lamp;
    private HomeCell cell;
    private ThoughtLine thoughts;
    private float nextKnockTime;

    /// <summary>The hostage of the other player, or null while this player is alone.</summary>
    public static HostageAvatar Other { get; private set; }

    /// <summary>The hostage of this player, or null before he is in a room.</summary>
    public static HostageAvatar Mine { get; private set; }

    // Fusion calls this when the object appears, on both computers.
    private void Awake()
    {
        if (knockAction.bindings.Count == 0)
        {
            knockAction.AddBinding(DefaultKeys.Knock);
            knockAction.AddBinding(DefaultKeys.PadKnock);
        }
    }

    private void OnEnable()
    {
        knockAction.Enable();
    }

    private void OnDisable()
    {
        knockAction.Disable();
    }

    public override void Spawned()
    {
        thoughts = FindAnyObjectByType<ThoughtLine>();
        knockSound.maxDistance = knockRange;
        if (HasStateAuthority)
        {
            Mine = this;
            hero = FindAnyObjectByType<FirstPersonMovement>().transform;
            lamp = FindAnyObjectByType<Lamp>();
            cell = FindAnyObjectByType<HomeCell>();
            body.SetActive(false);
        }
        else
        {
            Other = this;
            roomLight.WalkIn(FindAnyObjectByType<RoomLights>());
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Mine == this)
        {
            Mine = null;
        }
        if (Other == this)
        {
            Other = null;
        }
    }

    // Fusion calls this many times a second, only for the owner. What is written here is sent to the other player.
    public override void FixedUpdateNetwork()
    {
        // The body turns only around the up axis: where he looks up and down is not shown.
        transform.SetPositionAndRotation(hero.position, Quaternion.Euler(0f, hero.eulerAngles.y, 0f));
        LampIsLit = lamp != null && lamp.IsLit;
        IsInCell = cell != null && cell.HeroIsInside;
        IsBehindTheWall = cell != null && cell.HeroIsBehindTheWall;
    }

    // Fusion calls this every frame, on both computers.
    public override void Render()
    {
        lampLight.enabled = LampIsLit && !HasStateAuthority;
        if (HasStateAuthority && !GameTime.IsStopped && Time.time >= nextKnockTime && knockAction.WasPressedThisFrame())
        {
            nextKnockTime = Time.time + secondsBetweenKnocks;
            KnockRpc();
        }
    }

    // Sent by the hostage who knocks, to both computers: each plays the sound where he stands.
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void KnockRpc()
    {
        knockSound.Play();
        bool isTheOther = !HasStateAuthority && Mine != null;
        if (isTheOther && thoughts != null && CoopRules.HearsKnock(transform.position, Mine.transform.position, knockRange))
        {
            thoughts.Show(thoughtWhenHeard, thoughtSeconds);
        }
    }
}
