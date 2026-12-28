using System.Threading.Tasks;
using Fusion;
using UnityEngine;

/// <summary>
/// Connects this player to a room of two hostages, with Photon Fusion in shared mode: every player owns his own hostage
/// and sends it to the other. When the player is in the room, his hostage is made (a HostageAvatar), and the other
/// player sees it. Leaving the level leaves the room.
/// </summary>
public class CoopGame : MonoBehaviour
{
    [Tooltip("The hostage every player makes for himself. The other player sees it")]
    [SerializeField] private NetworkObject hostagePrefab;

    [Tooltip("What the two share: the guards, the hope, the tunnel and the checks of the cell. The first player in the room makes it")]
    [SerializeField] private NetworkObject sharedDayPrefab;

    [Tooltip("Two hostages in a room")]
    [SerializeField] private int playersInRoom = 2;

    [Tooltip("The name of every room starts with this, and then comes its number")]
    [SerializeField] private string roomName = "night-";

    [Tooltip("How many rooms he tries, when the first ones are full, before he gives up")]
    [SerializeField] private int mostRooms = 20;

    [Header("What the player reads")]
    [SerializeField] private float messageSeconds = 6f;
    [SerializeField] private string wordsWhenLooking = "Looking for the other hostage...";
    [SerializeField] private string wordsWhenAlone = "I am alone here for now. Someone may still come.";
    [SerializeField] private string wordsWhenTogether = "I am not alone. There is someone else here.";
    [SerializeField] private string wordsWhenHeLeft = "He is gone. I am alone again.";
    [SerializeField] private string wordsWhenFailed = "No way to reach anyone. I am alone here.";

    private NetworkRunner runner;
    private ThoughtLine thoughts;
    private int playersSeen;

    /// <summary>True while the room is still being joined.</summary>
    public bool IsLooking { get; private set; } = true;

    /// <summary>True when this player is in a room.</summary>
    public bool IsConnected => runner != null && runner.IsRunning;

    /// <summary>How many hostages a full room has.</summary>
    public int PlayersInRoom => playersInRoom;

    /// <summary>How many hostages are in the room now, with this one. 0 while he is not in a room.</summary>
    public int PlayersNow { get; private set; }

    private async void Start()
    {
        thoughts = FindAnyObjectByType<ThoughtLine>();
        Say(wordsWhenLooking);
        await Join();
    }

    /// <summary>
    /// The rooms have fixed names, and every player tries them in the same order, until one of them has a place for him.
    /// The server opens a room for the first who asks for its name and puts the second in it, also when both ask at the very same moment.
    /// </summary>
    private async Task Join()
    {
        StartGameResult result = null;
        for (int number = 1; number <= mostRooms && (result == null || result.ShutdownReason == ShutdownReason.GameIsFull); number++)
        {
            result = await Enter(roomName + number);
            // The level may have been left while the room was being joined.
            if (this == null)
            {
                return;
            }
        }
        IsLooking = false;
        if (!result.Ok)
        {
            Debug.LogWarning($"The room was not joined: {result.ShutdownReason} {result.ErrorMessage}");
            Say(wordsWhenFailed);
            return;
        }
        Transform hero = FindAnyObjectByType<FirstPersonMovement>().transform;
        runner.Spawn(hostagePrefab, hero.position, hero.rotation, runner.LocalPlayer);
        // The first player in the room is its "master client". He makes what the two share, once.
        // When he leaves, Fusion gives it to the player who stays.
        if (runner.IsSharedModeMasterClient || CoopChoice.IsOffline)
        {
            runner.Spawn(sharedDayPrefab);
        }
    }

    private Task<StartGameResult> Enter(string room)
    {
        // The runner is Fusion's object for one player in one room. It gets its own object, so it can be removed with the room.
        runner = new GameObject("Network Runner").AddComponent<NetworkRunner>();
        return runner.StartGame(new StartGameArgs
        {
            GameMode = CoopChoice.IsOffline ? GameMode.Single : GameMode.Shared,
            SessionName = room,
            PlayerCount = playersInRoom,
        });
    }

    private void Update()
    {
        // 0 when the room is gone, also when the internet was lost in the middle: then he is told, and goes on alone.
        PlayersNow = IsConnected ? CountPlayers() : 0;
        GameTime.WorldGoesOn = PlayersNow >= playersInRoom;
        if (PlayersNow != playersSeen)
        {
            Say(PlayersNow >= playersInRoom ? wordsWhenTogether : playersSeen == 0 ? wordsWhenAlone : wordsWhenHeLeft);
            playersSeen = PlayersNow;
        }
    }

    private int CountPlayers()
    {
        int count = 0;
        foreach (PlayerRef _ in runner.ActivePlayers)
        {
            count++;
        }
        return count;
    }

    private void Say(string words)
    {
        if (thoughts != null)
        {
            thoughts.Show(words, messageSeconds);
        }
    }

    private void OnDestroy()
    {
        GameTime.WorldGoesOn = false;
        if (runner != null)
        {
            runner.Shutdown();
        }
    }
}
