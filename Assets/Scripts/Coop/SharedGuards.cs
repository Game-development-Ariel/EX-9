using Fusion;
using UnityEngine;

/// <summary>
/// The guards, for two players. They think on one computer only: the one that owns this object (the first player in the room).
/// That computer sends where every guard stands and where he looks, and the other computer only shows them.
/// The eyes and the ears of a shown guard still work for the hostage of their own computer. What they notice is told to the thinking
/// computer, and the guard there runs after that hostage. When he has him, the hostage is told that he was caught.
/// </summary>
public class SharedGuards : NetworkBehaviour, ISecondHostage, IStateAuthorityChanged
{
    // The arrays below have room for this many guards.
    private const int MostGuards = 8;

    [Tooltip("Raised on the computer of the hostage who was caught, as in the game for one")]
    [SerializeField] private GameEvent playerCaught;

    [Tooltip("The part of the way to his sent place that a shown guard moves in a second")]
    [SerializeField] private float followRate = 12f;

    [Tooltip("A shown guard who is farther than this from his sent place, in meters, jumps to it")]
    [SerializeField] private float jumpDistance = 3f;

    [Tooltip("Seconds between two reports that the same hostage was seen")]
    [SerializeField] private float secondsBetweenReports = 2f;

    // What the thinking computer sends about every guard, by his number in the team.
    [Networked, Capacity(MostGuards)] private NetworkArray<Vector3> Places => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<float> Facings => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<float> HeadTurns => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<float> SightRanges => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<NetworkBool> LightsAreOn => default;

    [Networked, Capacity(MostGuards)] private NetworkArray<NetworkBool> Rest => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<NetworkBool> Sleep => default;
    [Networked, Capacity(MostGuards)] private NetworkArray<NetworkBool> Chase => default;

    private GuardTeam team;
    private WallWatch wallWatch;
    private TunnelWatch tunnelWatch;
    private NoiseAlarm alarm;
    private ThoughtLine thoughts;
    private LastCatch lastCatch;
    // Everything that makes the guards think. It is off on the computer that only shows them.
    private MonoBehaviour[] thinkers = new MonoBehaviour[0];
    private float nextReportTime;
    private float nextClueTime;
    private bool hadOther;
    private Vector3 lastPlace;
    // True while the guards of this computer were last told to think.
    private bool guardsThinkHere;

    // ---------------------------------------------------------------- what the guards ask about the second hostage

    public bool GuardsThinkElsewhere => !HasStateAuthority;
    public bool IsThere => HostageAvatar.Other != null;
    public Vector3 Place
    {
        get
        {
            // He may leave the room while a guard runs after him. Until the guard is told, the last place is the answer.
            if (IsThere)
            {
                lastPlace = HostageAvatar.Other.transform.position;
            }
            return lastPlace;
        }
    }
    public bool IsInCell => IsThere && HostageAvatar.Other.IsInCell;
    public bool IsBehindTheWall => IsThere && HostageAvatar.Other.IsBehindTheWall;

    public bool IsNoticedInTheTunnel => IsThere && HostageAvatar.Other.Acts.IsNoticedInTheTunnel;
    public bool IsMovingStones => IsThere && HostageAvatar.Other.Acts.IsMovingStones;

    public void TellThought(string words, float seconds)
    {
        ThoughtRpc(words, seconds);
    }

    public void TellClue(GuardBrain guard, GuardClue clue)
    {
        for (int i = 0; i < team.Guards.Count; i++)
        {
            if (team.Guards[i] == guard)
            {
                ClueRpc(i, clue);
            }
        }
    }

    public void TellHeWasCaught(string reason)
    {
        YouWereCaughtRpc(reason);
    }

    public void TellCameraSawMe()
    {
        CameraSawRpc();
    }

    // ---------------------------------------------------------------- who thinks

    public override void Spawned()
    {
        team = FindAnyObjectByType<GuardTeam>();
        lastCatch = FindAnyObjectByType<LastCatch>();
        wallWatch = FindAnyObjectByType<WallWatch>();
        tunnelWatch = FindAnyObjectByType<TunnelWatch>();
        alarm = FindAnyObjectByType<NoiseAlarm>();
        thoughts = FindAnyObjectByType<ThoughtLine>();
        team.Other = this;
        thinkers = FindThinkers();
        guardsThinkHere = true;
        SetThinking(HasStateAuthority);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        // The level itself is closing, and there are no guards any more.
        if (team == null)
        {
            return;
        }
        // The room is gone (the internet was lost), and this player goes on alone. The guards must think here again.
        team.ForgetTheOther();
        team.Other = null;
        SetThinking(true);
    }

    // Fusion calls this when the object gets a new owner: the first player left, and now the guards think here.
    public void StateAuthorityChanged()
    {
        SetThinking(HasStateAuthority);
    }

    private MonoBehaviour[] FindThinkers()
    {
        var found = new System.Collections.Generic.List<MonoBehaviour>();
        foreach (GuardBrain guard in team.Guards)
        {
            found.Add(guard);
            found.Add(guard.GetComponent<GuardPoses>());
        }
        found.AddRange(FindObjectsByType<CellRounds>(FindObjectsSortMode.None));
        // The ears (WallWatch, TunnelWatch, GuardHearing, NoiseAlarm) stay on: here they hear the hostage of this computer.
        found.AddRange(FindObjectsByType<MissingThings>(FindObjectsSortMode.None));
        found.AddRange(FindObjectsByType<PowerRepair>(FindObjectsSortMode.None));
        // What the level itself turned off stays off, whoever thinks.
        found.RemoveAll(thinker => thinker == null || !thinker.enabled);
        return found.ToArray();
    }

    private void SetThinking(bool thinksHere)
    {
        if (thinksHere == guardsThinkHere)
        {
            return;
        }
        guardsThinkHere = thinksHere;
        foreach (MonoBehaviour thinker in thinkers)
        {
            // Some of them may be gone already when the level closes.
            if (thinker != null)
            {
                thinker.enabled = thinksHere;
            }
        }
        if (thinksHere)
        {
            foreach (GuardBrain guard in team.Guards)
            {
                guard.StartThinkingHere();
            }
        }
    }

    // ---------------------------------------------------------------- sending and showing

    // Fusion calls this many times a second, only on the computer where the guards think.
    public override void FixedUpdateNetwork()
    {
        for (int i = 0; i < team.Guards.Count && i < MostGuards; i++)
        {
            GuardBrain guard = team.Guards[i];
            Places.Set(i, guard.transform.position);
            Facings.Set(i, guard.transform.eulerAngles.y);
            HeadTurns.Set(i, guard.Motor.HeadTurn);
            SightRanges.Set(i, guard.Eyes.Range);
            LightsAreOn.Set(i, guard.Eyes.Flashlight.enabled);
            Rest.Set(i, guard.IsResting);
            Sleep.Set(i, guard.IsAsleep);
            Chase.Set(i, guard.IsChasing);
        }
        if (hadOther && !IsThere)
        {
            team.ForgetTheOther();
        }
        hadOther = IsThere;
    }

    // Fusion calls this every frame, on both computers.
    public override void Render()
    {
        if (HasStateAuthority)
        {
            return;
        }
        for (int i = 0; i < team.Guards.Count && i < MostGuards; i++)
        {
            Show(team.Guards[i], i);
        }
    }

    private void Show(GuardBrain guard, int number)
    {
        Transform body = guard.transform;
        Vector3 place = Places[number];
        float part = Mathf.Min(1f, followRate * Time.deltaTime);
        bool isFar = Vector3.Distance(body.position, place) > jumpDistance;
        body.position = isFar ? place : Vector3.Lerp(body.position, place, part);
        float facing = isFar ? Facings[number] : Mathf.LerpAngle(body.eulerAngles.y, Facings[number], part);
        body.rotation = Quaternion.Euler(0f, facing, 0f);
        guard.Motor.ShowHeadTurn(HeadTurns[number]);
        guard.Eyes.Flashlight.enabled = LightsAreOn[number];
        guard.ShowFromFar(Rest[number], Sleep[number], Chase[number]);

        // His eyes look for the hostage of this computer, as far as he sees on the computer where he thinks.
        guard.Eyes.LookFromFar(guard.Plan, SightRanges[number]);
        if (guard.Eyes.Exposure >= 1f && Time.time >= nextReportTime)
        {
            nextReportTime = Time.time + secondsBetweenReports;
            SeenByGuardRpc(number);
        }
        else if (Time.time >= nextClueTime && !guard.IsAsleep && (guard.HalfSeesHero || team.HeroIsHeardBy(guard)))
        {
            nextClueTime = Time.time + secondsBetweenReports;
            TellClue(guard, guard.HalfSeesHero ? GuardClue.HalfSeen : GuardClue.Steps);
        }
    }

    // ---------------------------------------------------------------- messages between the two computers

    // Sent by the computer that shows the guards. Only the computer where they think gets it.
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void SeenByGuardRpc(int guardNumber)
    {
        team.OtherWasSeen(team.Guards[guardNumber]);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void ClueRpc(int guardNumber, GuardClue clue)
    {
        GuardBrain guard = team.Guards[guardNumber];
        switch (clue)
        {
            case GuardClue.WorkInTheTunnel:
                tunnelWatch.RunToTheOther(guard);
                break;
            case GuardClue.StonesInTheWall:
                wallWatch.RunToTheOther(guard);
                break;
            case GuardClue.SeesWorkAtTheWall:
                team.OtherWasSeenAtTheWall(guard);
                break;
            case GuardClue.FarNoise:
                alarm.Come(guard, IsBehindTheWall ? tunnelWatch.PlaceToLook : Place);
                break;
            case GuardClue.HalfSeen:
            case GuardClue.Steps:
                guard.LookFor(Place, clue == GuardClue.HalfSeen);
                break;
        }
    }

    // Sent by the computer where the guards think: what the other hostage understands about a guard who came for him.
    [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
    private void ThoughtRpc(string words, float seconds)
    {
        thoughts.Show(words, seconds);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void CameraSawRpc()
    {
        team.CameraSawOther();
    }

    // Sent by the computer where the guards think, to the other one: a guard has its hostage.
    [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
    private void YouWereCaughtRpc(string reason)
    {
        if (lastCatch != null)
        {
            lastCatch.Remember(reason);
        }
        playerCaught.Raise();
    }
}
