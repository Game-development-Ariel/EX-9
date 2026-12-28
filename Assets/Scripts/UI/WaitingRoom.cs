using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The waiting room of the game for two: a dark screen over the level, shown while this player waits for the second hostage.
/// The night doesn't start under it: the time of the game stands until the other one comes, or until the player chooses
/// to go on alone. When the other hostage comes there is a knock, his light on the screen is lit, and the dark fades into the cell.
/// The time of the game stands here, so everything on this screen moves by the real time (unscaled).
/// </summary>
public class WaitingRoom : MonoBehaviour
{
    [Tooltip("The object that connects the two players. The room asks it how many hostages are here")]
    [SerializeField] private CoopGame game;

    [Tooltip("The whole screen. It fades out when the waiting is over")]
    [SerializeField] private CanvasGroup screen;

    [Tooltip("The line that says what is happening now")]
    [SerializeField] private Text status;

    [Tooltip("The small light of the other hostage. Weak while he is not here")]
    [SerializeField] private Image otherLight;

    [SerializeField] private Button aloneButton;
    [SerializeField] private Button backButton;

    [Tooltip("The knock on the wall, when the other hostage comes")]
    [SerializeField] private AudioSource knock;

    [Tooltip("Leaves to the main menu. Escape by default")]
    [SerializeField] private InputAction backAction = new InputAction(type: InputActionType.Button);

    [Header("What the player reads")]
    [SerializeField] private string wordsWhenLooking = "Listening to the dark";
    [SerializeField] private string wordsWhenAlone = "Nobody yet. Listening";
    [SerializeField] private string wordsWhenFailed = "The dark does not answer";
    [SerializeField] private string wordsWhenTogether = "A knock on the wall. You are not alone.";

    [Header("Times, in seconds")]
    [Tooltip("How long the words of the meeting stay before the dark starts to fade")]
    [SerializeField] private float secondsOfMeeting = 2.5f;
    [SerializeField] private float fadeSeconds = 1.5f;
    [Tooltip("A new dot is added to the waiting words this often")]
    [SerializeField] private float secondsPerDot = 0.6f;
    [SerializeField] private int mostDots = 3;

    [Header("Looking again, in seconds")]
    [Tooltip("Whoever waits alone looks for another room after a time between these two. It is not the same time for two players, so they don't leave their rooms together")]
    [SerializeField] private float shortestWait = 5f;
    [SerializeField] private float longestWait = 12f;

    [Header("The light of the other hostage")]
    [Range(0f, 1f)]
    [SerializeField] private float weakLight = 0.12f;
    [Range(0f, 1f)]
    [SerializeField] private float fullLight = 1f;
    [Tooltip("How fast his light comes on, in parts of the full light a second")]
    [SerializeField] private float lightRate = 1.5f;

    private PauseMenu pause;
    private int playersToStart;
    private bool isLeaving;
    private bool otherIsHere;
    private float secondsUntilFade;
    private float looksAgainAt;

    /// <summary>True while the screen is up and the night waits.</summary>
    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (backAction.bindings.Count == 0)
        {
            backAction.AddBinding(DefaultKeys.Escape);
        }
        if (CoopChoice.StartsAtOnce)
        {
            screen.gameObject.SetActive(false);
            return;
        }
        IsOpen = true;
        playersToStart = game.PlayersInRoom;
        GameTime.Stop(this);
        // Escape belongs to this screen for now, and not to the pause window of the level.
        pause = FindAnyObjectByType<PauseMenu>();
        if (pause != null)
        {
            pause.enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        SetLight(weakLight);
        WaitForAWhile();
    }

    private void OnEnable()
    {
        backAction.Enable();
        aloneButton.onClick.AddListener(GoOnAlone);
        backButton.onClick.AddListener(BackToTheMenu);
    }

    private void OnDisable()
    {
        backAction.Disable();
        aloneButton.onClick.RemoveListener(GoOnAlone);
        backButton.onClick.RemoveListener(BackToTheMenu);
    }

    private void OnDestroy()
    {
        // The level may be left while the screen is up. The time must not stay stopped for the next scene.
        GameTime.Go(this);
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }
        float lightGoal = otherIsHere ? fullLight : weakLight;
        SetLight(Mathf.MoveTowards(otherLight.color.a, lightGoal, lightRate * Time.unscaledDeltaTime));
        if (isLeaving)
        {
            FadeOut();
            return;
        }
        if (backAction.WasPressedThisFrame())
        {
            BackToTheMenu();
            return;
        }
        if (game.PlayersNow >= playersToStart)
        {
            MeetTheOther();
            return;
        }
        if (game.IsLooking)
        {
            WaitForAWhile();
        }
        else if (Time.unscaledTime >= looksAgainAt)
        {
            game.LookAgain();
        }
        string words = game.IsLooking ? wordsWhenLooking : game.IsConnected ? wordsWhenAlone : wordsWhenFailed;
        // The dots count the waiting: none, one, two, three, and again.
        int dots = (int)(Time.unscaledTime / secondsPerDot) % (mostDots + 1);
        status.text = words + new string('.', dots);
    }

    /// <summary>The player doesn't wait any more. The night starts for him alone, and the other hostage can still come later.</summary>
    public void GoOnAlone()
    {
        if (IsOpen && !isLeaving)
        {
            isLeaving = true;
            secondsUntilFade = 0f;
        }
    }

    /// <summary>The time until he looks again is counted from the moment he is in a room.</summary>
    private void WaitForAWhile()
    {
        looksAgainAt = Time.unscaledTime + Random.Range(shortestWait, longestWait);
    }

    private void MeetTheOther()
    {
        otherIsHere = true;
        isLeaving = true;
        secondsUntilFade = secondsOfMeeting;
        status.text = wordsWhenTogether;
        knock.Play();
    }

    private void FadeOut()
    {
        secondsUntilFade -= Time.unscaledDeltaTime;
        if (secondsUntilFade > 0f)
        {
            return;
        }
        // The buttons are not for a screen that is going away.
        screen.interactable = false;
        screen.alpha = Mathf.MoveTowards(screen.alpha, 0f, Time.unscaledDeltaTime / fadeSeconds);
        if (screen.alpha <= 0f)
        {
            Close();
        }
    }

    private void Close()
    {
        IsOpen = false;
        screen.gameObject.SetActive(false);
        GameTime.Go(this);
        if (pause != null)
        {
            pause.enabled = true;
        }
        // In a browser the mouse is caught only after a click. Then the first click in the cell catches it.
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void BackToTheMenu()
    {
        GameTime.Go(this);
        RestartNote.Clear();
        SceneManager.LoadScene(SceneNumbers.MainMenu);
    }

    private void SetLight(float strength)
    {
        Color color = otherLight.color;
        color.a = strength;
        otherLight.color = color;
    }
}
