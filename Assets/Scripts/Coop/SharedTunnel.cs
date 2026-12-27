using Fusion;
using UnityEngine;

/// <summary>
/// One tunnel for two hostages. A meter that one of them digs is gone for both, and meters that fall in are back for both.
/// Whoever digs while the other is beside him in the tunnel digs fast, and whoever digs alone is slower.
/// </summary>
public class SharedTunnel : NetworkBehaviour
{
    // The digger himself is one hostage at the earth. With the other beside him they are two.
    private const int Alone = 1;
    private const int Together = 2;

    [Tooltip("How many times longer a meter takes for a hostage who digs alone")]
    [SerializeField] private float timesLongerAlone = 1.5f;

    [Tooltip("Closer than this, in meters, the other one in the tunnel counts as digging with him")]
    [SerializeField] private float besideDistance = 3f;

    /// <summary>How many meters are dug, on the computer that owns this object. A player who joins late starts from it.</summary>
    [Networked] private int MetersNow { get; set; }

    private DigSite site;

    /// <summary>How many times longer a meter takes for a hostage who digs alone. The tests change it.</summary>
    public float TimesLongerAlone
    {
        get => timesLongerAlone;
        set => timesLongerAlone = value;
    }

    public override void Spawned()
    {
        site = FindAnyObjectByType<DigSite>();
        if (site == null)
        {
            return;
        }
        site.DugByHand += TellMeterDug;
        site.FreshMetersLost += TellMetersLost;
        if (!HasStateAuthority)
        {
            site.FollowMeters(MetersNow);
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (site != null)
        {
            site.DugByHand -= TellMeterDug;
            site.FreshMetersLost -= TellMetersLost;
            site.WorkTimes = 1f;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (site != null)
        {
            MetersNow = site.MetersDug;
        }
    }

    public override void Render()
    {
        if (site != null)
        {
            // One meter "takes 1" together, so the result is how many times longer it takes now.
            site.WorkTimes = CoopRules.DigSeconds(1f, OtherIsBeside ? Together : Alone, timesLongerAlone);
        }
    }

    /// <summary>True when the other hostage is in the tunnel too, close to this one.</summary>
    private bool OtherIsBeside
    {
        get
        {
            HostageAvatar mine = HostageAvatar.Mine;
            HostageAvatar other = HostageAvatar.Other;
            return mine != null && other != null && other.IsBehindTheWall
                && CoopRules.AreClose(mine.transform.position, other.transform.position, besideDistance);
        }
    }

    private void TellMeterDug()
    {
        MeterDugRpc(Runner.LocalPlayer);
    }

    private void TellMetersLost(int meters)
    {
        MetersLostRpc(Runner.LocalPlayer, meters);
    }

    // Sent to everyone. The player who sent it already has the change, so he skips it.
    [Rpc(RpcSources.All, RpcTargets.All)]
    private void MeterDugRpc(PlayerRef by)
    {
        if (by != Runner.LocalPlayer)
        {
            site.FollowMeters(site.MetersDug + 1);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.All)]
    private void MetersLostRpc(PlayerRef by, int meters)
    {
        if (by != Runner.LocalPlayer)
        {
            site.FollowMeters(site.MetersDug - meters);
        }
    }
}
