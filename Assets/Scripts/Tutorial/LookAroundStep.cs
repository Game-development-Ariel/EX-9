using UnityEngine;

/// <summary>A tutorial step that is done when the player has turned the hero enough: he looked around.</summary>
public class LookAroundStep : TutorialStep
{
    [Tooltip("The hero. His turning left and right is measured")]
    [SerializeField] private Transform hero;

    [Tooltip("How many degrees of turning, in both directions together, count as looking around")]
    [SerializeField] private float degreesToTurn = 120f;

    private TurnMeter meter;

    public override bool IsDone => meter != null && meter.TotalDegrees >= degreesToTurn;

    public override void Begin()
    {
        meter = new TurnMeter();
    }

    private void Update()
    {
        // eulerAngles.y is the angle around the up axis: turning left and right.
        meter?.Record(hero.eulerAngles.y);
    }
}
