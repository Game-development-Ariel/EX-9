using UnityEngine;

/// <summary>
/// The sound of the opening film: the party music, whose volume every part of the film sets (0 cuts it),
/// and one looping sound for the part, like the heartbeat. Everything stops when the film ends.
/// </summary>
public class OpeningAudio : MonoBehaviour
{
    [SerializeField] private OpeningFilm film;
    [SerializeField] private GameEvent openingFinished;

    [Tooltip("Plays the party music in a loop")]
    [SerializeField] private AudioSource music;

    [Tooltip("Plays the looping sound of the current part")]
    [SerializeField] private AudioSource loop;

    private void OnEnable()
    {
        film.BeatStarted += PlayBeat;
        openingFinished.Subscribe(StopAll);
    }

    private void OnDisable()
    {
        film.BeatStarted -= PlayBeat;
        openingFinished.Unsubscribe(StopAll);
    }

    private void PlayBeat(OpeningBeat beat)
    {
        // The music is cut at once and not faded: in the design the sudden silence is what scares.
        music.volume = beat.musicVolume;
        if (beat.musicVolume > 0f && !music.isPlaying)
        {
            music.Play();
        }

        if (loop.clip != beat.loopingSound)
        {
            loop.clip = beat.loopingSound;
            if (beat.loopingSound != null)
            {
                loop.Play();
            }
            else
            {
                loop.Stop();
            }
        }
    }

    private void StopAll()
    {
        music.Stop();
        loop.Stop();
    }
}
