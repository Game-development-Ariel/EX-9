using UnityEngine;

/// <summary>A tutorial step that is done when the hero comes close to a place. The height is ignored.</summary>
public class ReachStep : TutorialStep
{
    [SerializeField] private Transform hero;
    [SerializeField] private Transform place;

    [Tooltip("How close counts as reaching, in meters")]
    [SerializeField] private float distance = 1.3f;

    public override bool IsDone
    {
        get
        {
            Vector3 toPlace = place.position - hero.position;
            toPlace.y = 0f; // The hero's position is at his middle and the place may be on the floor.
            return toPlace.magnitude <= distance;
        }
    }
}
