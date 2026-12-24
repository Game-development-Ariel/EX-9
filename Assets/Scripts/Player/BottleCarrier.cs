using UnityEngine;

/// <summary>Remembers if the hero carries the water bottle. Being caught makes him drop it.</summary>
public class BottleCarrier : MonoBehaviour
{
    [SerializeField] private GameEvent bottlePicked;
    [SerializeField] private GameEvent bottleDropped;
    [SerializeField] private GameEvent bottleDelivered;
    [SerializeField] private GameEvent playerCaught;

    public bool HasBottle { get; private set; }

    private void OnEnable()
    {
        playerCaught.Subscribe(Drop);
    }

    private void OnDisable()
    {
        playerCaught.Unsubscribe(Drop);
    }

    public void PickUp()
    {
        HasBottle = true;
        bottlePicked.Raise();
    }

    /// <summary>The hero is back on the mattress with the bottle.</summary>
    public void Deliver()
    {
        HasBottle = false;
        bottleDelivered.Raise();
    }

    private void Drop()
    {
        if (HasBottle)
        {
            HasBottle = false;
            bottleDropped.Raise(); // The bottle goes back to where it was found.
        }
    }
}
