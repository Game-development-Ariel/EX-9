using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The menu button "Play with a friend": it opens the level for two, and the level looks for a second hostage.</summary>
[RequireComponent(typeof(Button))]
public class PlayTogetherButton : MonoBehaviour
{
    [Tooltip("The name of the scene the two play in. It must be in the build's list of scenes")]
    [SerializeField] private string sceneName;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(Load);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(Load);
    }

    private void Load()
    {
        CoopChoice.IsOn = true;
        SceneManager.LoadScene(sceneName);
    }
}
