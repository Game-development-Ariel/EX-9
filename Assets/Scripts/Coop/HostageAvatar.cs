using Fusion;
using UnityEngine;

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

    /// <summary>True while the lamp in his hand is lit.</summary>
    [Networked] public NetworkBool LampIsLit { get; set; }

    /// <summary>True while he is in his cell, where a prisoner should be.</summary>
    [Networked] public NetworkBool IsInCell { get; set; }

    /// <summary>True while he is behind the wall of the cell: in the shaft or in the tunnel he digs.</summary>
    [Networked] public NetworkBool IsBehindTheWall { get; set; }

    // The hero of this player's scene, his lamp and his cell. Only the owner uses them.
    private Transform hero;
    private Lamp lamp;
    private HomeCell cell;

    /// <summary>The hostage of the other player, or null while this player is alone.</summary>
    public static HostageAvatar Other { get; private set; }

    /// <summary>The hostage of this player, or null before he is in a room.</summary>
    public static HostageAvatar Mine { get; private set; }

    // Fusion calls this when the object appears, on both computers.
    public override void Spawned()
    {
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
    }
}
