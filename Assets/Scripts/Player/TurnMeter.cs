using UnityEngine;

/// <summary>
/// Adds up how many degrees something has turned, in both directions together.
/// The tutorial uses it to know that the player really looked around.
/// It is plain logic with no Unity object, so it is tested alone.
/// </summary>
public class TurnMeter
{
    private float lastAngle;
    private bool hasLastAngle;

    /// <summary>All the turning so far, in degrees. Turning left and then right adds up, it doesn't cancel.</summary>
    public float TotalDegrees { get; private set; }

    /// <summary>Call it every frame with the current angle, in degrees.</summary>
    public void Record(float angle)
    {
        if (hasLastAngle)
        {
            // DeltaAngle gives the short way between two angles, so passing from 359 to 1 counts as 2 degrees and not 358.
            TotalDegrees += Mathf.Abs(Mathf.DeltaAngle(lastAngle, angle));
        }
        lastAngle = angle;
        hasLastAngle = true;
    }
}
