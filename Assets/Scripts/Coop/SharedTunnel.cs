using Fusion;
using UnityEngine;

/// <summary>
/// One tunnel for two hostages. The earth goes back for both with every stroke of one of them, a meter that one of them digs is gone for both,
/// and meters that fall in are back for both.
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
    private float lastStroke;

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
            site.OtherFinishes = false;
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
            FollowTheEarth();
        }
    }

    /// <summary>The meter the other one digs now is half dug here too, and its face goes back when his spade hits.</summary>
    private void FollowTheEarth()
    {
        float stroke = SpadeStroke.PartAt(Time.time);
        bool hasHit = SpadeStroke.Landed(lastStroke, stroke);
        lastStroke = stroke;

        HostageAvatar other = HostageAvatar.Other;
        EarthBlock block = site.CurrentBlock;
        bool isSameMeter = other != null && block != null && other.Acts.MetersDug == site.MetersDug;
        bool otherDigsIt = isSameMeter && other.Acts.IsDigging;
        // When both dig it, the one who came to the room first finishes it for both.
        site.OtherFinishes = otherDigsIt && other.Object.StateAuthority.PlayerId < Runner.LocalPlayer.PlayerId;
        if (!isSameMeter)
        {
            return;
        }
        float before = block.Dig.Progress;
        block.Dig.FollowProgress(other.Acts.DigPart);
        bool hasNewPart = block.Dig.Progress > before;
        // A part he dug before this player came is seen at once.
        if (otherDigsIt ? hasHit : hasNewPart)
        {
            block.ShowDug(block.Dig.Progress);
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
        MeterDugRpc(Runner.LocalPlayer, site.MetersDug);
    }

    private void TellMetersLost(int meters)
    {
        MetersLostRpc(Runner.LocalPlayer, meters);
    }

    // Sent to everyone. The player who sent it already has the change, so he skips it.
    [Rpc(RpcSources.All, RpcTargets.All)]
    private void MeterDugRpc(PlayerRef by, int metersThere)
    {
        if (by != Runner.LocalPlayer)
        {
            // When both finished the same meter at the same moment, it is one meter and not two.
            site.FollowMeters(Mathf.Max(site.MetersDug, metersThere));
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
