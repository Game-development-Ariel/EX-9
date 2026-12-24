using UnityEngine;

/// <summary>
/// The water bottle. The hero takes it by walking into it, and it comes back to its place when he drops it.
/// </summary>
public class WaterBottle : MonoBehaviour
{
    [SerializeField] private GameEvent bottleDropped;

    [Tooltip("The child with the picture and the glow. It is turned off while the hero carries the bottle")]
    [SerializeField] private GameObject visibleBottle;

    private void OnEnable()
    {
        bottleDropped.Subscribe(Show);
    }

    private void OnDisable()
    {
        bottleDropped.Unsubscribe(Show);
    }

    private void Show()
    {
        visibleBottle.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (visibleBottle.activeSelf && other.TryGetComponent(out BottleCarrier carrier) && !carrier.HasBottle)
        {
            carrier.PickUp();
            visibleBottle.SetActive(false);
        }
    }
}
