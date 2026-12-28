using UnityEngine;

/// <summary>
/// What is heard from the other hostage, from where he stands: his strokes on the earth and on the stones, and his hand on the door or the blanket.
/// One sound for every action.
/// </summary>
public class HostageSounds : MonoBehaviour
{
    [SerializeField] private HostagePoses poses;

    [Tooltip("Where the sounds come from: his hands")]
    [SerializeField] private AudioSource source;

    [SerializeField] private SoundSet earth = new SoundSet();
    [SerializeField] private SoundSet stone = new SoundSet();
    [SerializeField] private SoundSet touch = new SoundSet();

    private void OnEnable()
    {
        poses.StrokeLanded += OnStroke;
    }

    private void OnDisable()
    {
        poses.StrokeLanded -= OnStroke;
    }

    /// <summary>His hand moved a thing they share.</summary>
    public void Touch()
    {
        touch.Play(source);
    }

    private void OnStroke(HostageWork work)
    {
        (work == HostageWork.DigsEarth ? earth : stone).Play(source);
    }
}
