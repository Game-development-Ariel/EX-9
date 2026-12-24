using UnityEngine;

/// <summary>
/// The rules of the tutorial stage: being caught costs hope, and bringing the water to the mattress gives hope and wins the stage.
/// The stage can't be lost: the hope has a floor (see Hope), and a catch only sends the hero back to his cell.
/// </summary>
public class TutorialRound : MonoBehaviour
{
    [SerializeField] private Hope hope;

    [Header("Events it listens to")]
    [SerializeField] private GameEvent playerCaught;
    [SerializeField] private GameEvent bottleDelivered;

    [Header("Events it raises")]
    [SerializeField] private GameEvent levelWon;

    [Tooltip("How much hope is lost every time the hero is caught")]
    [SerializeField] private int hopeLostWhenCaught = 5;

    [Tooltip("How much hope the water gives. 10 in the design")]
    [SerializeField] private int hopeFromWater = 10;

    private bool isWon;

    private void OnEnable()
    {
        playerCaught.Subscribe(OnCaught);
        bottleDelivered.Subscribe(OnDelivered);
    }

    private void OnDisable()
    {
        playerCaught.Unsubscribe(OnCaught);
        bottleDelivered.Unsubscribe(OnDelivered);
    }

    private void OnCaught()
    {
        if (!isWon)
        {
            hope.Lose(hopeLostWhenCaught);
        }
    }

    private void OnDelivered()
    {
        if (!isWon)
        {
            isWon = true;
            hope.Add(hopeFromWater);
            levelWon.Raise();
        }
    }
}
