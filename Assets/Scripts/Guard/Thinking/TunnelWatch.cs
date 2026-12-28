using UnityEngine;

/// <summary>
/// What the guards do about the hero's tunnel. Digging carries far, so a guard comes to see what the noise is. A guard who is close
/// and surely heard him, or saw his light, runs to the sandbags: whoever still works or still has a light when he is there is taken.
/// When it is dark and quiet he finds nothing, and stays there to listen.
/// </summary>
public class TunnelWatch : MonoBehaviour
{
    [SerializeField] private GuardTeam team;
    [SerializeField] private NoiseAlarm alarm;
    [SerializeField] private GuardHearing hearing;
    [SerializeField] private DigSite digSite;

    [Header("What a guard is sent to do")]
    [Tooltip("He surely heard the hero: he runs to look at the sandbags")]
    [SerializeField] private GuardErrand lookAtTheSandbags = new GuardErrand { seconds = 2f, runs = true };

    [Tooltip("He found nothing there: he stays and listens")]
    [SerializeField] private GuardErrand listen = new GuardErrand { seconds = 10f };

    [Tooltip("The same, when they heard a noise before")]
    [SerializeField] private GuardErrand listenLonger = new GuardErrand { seconds = 20f };

    [Header("What the hero thinks. {0} is the name of the guard")]
    [SerializeField] private string thoughtWhenHeard = "{0} heard something from the tunnel and is running here! Stop, and light out!";
    [SerializeField] private string thoughtWhenNothingFound = "{0} found nothing, but he suspects. He stays by the sandbags and listens.";
    [SerializeField] private string thoughtWhenHeLeft = "{0} left.";
    [SerializeField] private float thoughtSeconds = 7f;

    [Tooltip("Why he was caught")]
    [SerializeField] private string reason = "{0} came to look, and I did not stop.";

    /// <summary>Where the noise of the tunnel comes out, and a guard comes to look.</summary>
    public Vector3 PlaceToLook => hearing.Mouth;

    private void OnEnable()
    {
        hearing.Heard += RunToTheTunnel;
    }

    private void OnDisable()
    {
        hearing.Heard -= RunToTheTunnel;
    }

    private void Update()
    {
        if (digSite.IsNoisy)
        {
            alarm.CallSomebody(PlaceToLook);
        }
    }

    private void RunToTheTunnel(GuardBrain guard)
    {
        if (team.IsToldElsewhere(guard, GuardClue.WorkInTheTunnel))
        {
            return;
        }
        if (alarm.Run(guard, lookAtTheSandbags, () => LookAtTheTunnel(guard, false)))
        {
            team.Tell(guard, thoughtWhenHeard, thoughtSeconds);
        }
    }

    /// <summary>When two play: this guard heard the second hostage in the tunnel.</summary>
    public void RunToTheOther(GuardBrain guard)
    {
        if (alarm.Run(guard, lookAtTheSandbags, () => LookAtTheTunnel(guard, true)))
        {
            team.TellWhoever(true, guard, thoughtWhenHeard, thoughtSeconds);
        }
    }

    /// <summary>He is there. Whoever still gives himself away is caught, also when he came because of the other one.</summary>
    private void LookAtTheTunnel(GuardBrain guard, bool isAboutOther)
    {
        bool heroIsNoticed = hearing.GivesHimAway;
        bool otherIsNoticed = team.HasOther && team.Other.IsNoticedInTheTunnel;
        if (otherIsNoticed)
        {
            team.CatchOther(guard, reason);
        }
        if (heroIsNoticed)
        {
            team.Catch(guard, reason);
        }
        if (heroIsNoticed || otherIsNoticed)
        {
            return;
        }
        team.TellWhoever(isAboutOther, guard, thoughtWhenNothingFound, thoughtSeconds);
        guard.Send(alarm.HeardBefore ? listenLonger : listen, () => team.TellWhoever(isAboutOther, guard, thoughtWhenHeLeft, thoughtSeconds));
    }
}
