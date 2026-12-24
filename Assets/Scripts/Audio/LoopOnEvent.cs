using UnityEngine;

/// <summary>Starts a looping sound when an event is raised. The tunnel's ambience starts this way when the hero wakes up.</summary>
[RequireComponent(typeof(AudioSource))]
public class LoopOnEvent : MonoBehaviour
{
    [SerializeField] private GameEvent gameEvent;

    private void OnEnable()
    {
        gameEvent.Subscribe(StartLoop);
    }

    private void OnDisable()
    {
        gameEvent.Unsubscribe(StartLoop);
    }

    private void StartLoop()
    {
        GetComponent<AudioSource>().Play();
    }
}
