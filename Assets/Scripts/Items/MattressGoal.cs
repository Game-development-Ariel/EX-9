using UnityEngine;

/// <summary>The mattress in the hero's cell. Coming back to it with the water ends the stage.</summary>
public class MattressGoal : MonoBehaviour
{
    // OnTriggerStay and not Enter: after a catch the hero is put back on the mattress, already inside the trigger.
    private void OnTriggerStay(Collider other)
    {
        if (other.TryGetComponent(out BottleCarrier carrier) && carrier.HasBottle)
        {
            carrier.Deliver();
        }
    }
}
