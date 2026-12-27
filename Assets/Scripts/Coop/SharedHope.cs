using Fusion;
using UnityEngine;

/// <summary>
/// One hope for two hostages. Every change with a reason (a meter, food, a prayer, a catch) is told to the other player,
/// and he gets the same change. The number of the first player in the room is the true one, and the other follows it,
/// so the two never drift apart. Being close to each other gives hope, slowly.
/// </summary>
public class SharedHope : NetworkBehaviour
{
    [Tooltip("Closer than this, in meters, the two give each other strength")]
    [SerializeField] private float closeDistance = 3f;

    [Tooltip("The hope a whole minute close to each other gives")]
    [SerializeField] private float hopePerMinuteClose = 2f;

    [Tooltip("The short reason shown next to the hope bar")]
    [SerializeField] private string reasonClose = "not alone";

    [Tooltip("Seconds after a change here in which the true number is not followed, so the change is not undone before it gets there")]
    [SerializeField] private float quietSeconds = 1.5f;

    /// <summary>The true hope: the number on the computer that owns this object.</summary>
    [Networked] private int HopeNow { get; set; }

    private Hope hope;
    private LastPrayer lastPrayer;
    // True while a change that came from the other player is being made, so it is not sent back to him.
    private bool isFollowing;
    private float quietUntil;
    private float secondsClose;

    public override void Spawned()
    {
        hope = FindAnyObjectByType<Hope>();
        hope.ChangedBecause += TellTheOther;
        lastPrayer = FindAnyObjectByType<LastPrayer>();
        if (lastPrayer != null)
        {
            lastPrayer.VerseSaid += TellVerseSaid;
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (hope != null)
        {
            hope.ChangedBecause -= TellTheOther;
        }
        if (lastPrayer != null)
        {
            lastPrayer.VerseSaid -= TellVerseSaid;
            lastPrayer.IsSaidElsewhere = false;
        }
    }

    public override void FixedUpdateNetwork()
    {
        HopeNow = hope.Current;
        GiveHopeForBeingClose();
    }

    public override void Render()
    {
        if (lastPrayer != null)
        {
            // One hope runs out once: the computer that owns it says the last prayer for both.
            lastPrayer.IsSaidElsewhere = !HasStateAuthority;
        }
        if (!HasStateAuthority && Time.time >= quietUntil && hope.Current != HopeNow)
        {
            isFollowing = true;
            hope.Follow(HopeNow);
            isFollowing = false;
        }
    }

    private void GiveHopeForBeingClose()
    {
        if (HostageAvatar.Other == null || HostageAvatar.Mine == null)
        {
            return;
        }
        bool areClose = CoopRules.AreClose(HostageAvatar.Mine.transform.position, HostageAvatar.Other.transform.position, closeDistance);
        secondsClose = CoopRules.NextSecondsClose(secondsClose, areClose, Runner.DeltaTime);
        int points = CoopRules.HopeForBeingClose(secondsClose, hopePerMinuteClose);
        if (points > 0)
        {
            secondsClose -= CoopRules.SecondsPaidFor(points, hopePerMinuteClose);
            hope.Add(points, reasonClose);
        }
    }

    private void TellTheOther(int change, string reason)
    {
        if (isFollowing)
        {
            return;
        }
        quietUntil = Time.time + quietSeconds;
        HopeChangedRpc(Runner.LocalPlayer, change, reason);
    }

    private void TellVerseSaid()
    {
        VerseSaidRpc();
    }

    // Sent by the computer that owns the hope, after the hope of the verse.
    [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
    private void VerseSaidRpc()
    {
        if (lastPrayer != null)
        {
            lastPrayer.FollowVerse();
        }
    }

    // Sent to everyone. The player who sent it already has the change, so he skips it.
    [Rpc(RpcSources.All, RpcTargets.All)]
    private void HopeChangedRpc(PlayerRef by, int change, string reason)
    {
        if (by == Runner.LocalPlayer)
        {
            return;
        }
        isFollowing = true;
        if (change > 0)
        {
            hope.Add(change, reason);
        }
        else
        {
            hope.Lose(-change, reason);
        }
        isFollowing = false;
        quietUntil = Time.time + quietSeconds;
    }
}
