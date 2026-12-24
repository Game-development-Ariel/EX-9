using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole opening film as data: its parts in order, and how long it is.
/// </summary>
[CreateAssetMenu(menuName = "Tunnel/Opening Timeline")]
public class OpeningTimeline : ScriptableObject
{
    [Tooltip("The parts of the film, ordered by their start second")]
    public List<OpeningBeat> beats = new List<OpeningBeat>();

    [Tooltip("When the film ends, in seconds. Then the hero opens his eyes in the tunnel")]
    public float totalSeconds = 55f;

    /// <summary>
    /// The index of the part that plays at a moment of the film: the last part that has already started.
    /// Returns -1 before the first part starts, or when there are no parts.
    /// </summary>
    public int BeatIndexAt(float second)
    {
        int index = -1;
        for (int i = 0; i < beats.Count; i++)
        {
            if (beats[i].startSecond <= second)
            {
                index = i;
            }
        }
        return index;
    }
}
