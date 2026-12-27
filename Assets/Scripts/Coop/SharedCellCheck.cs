using Fusion;

/// <summary>
/// The checks of the cell, for two players. They are counted on the computer where the guards think, and the other
/// computer shows the same time to the next check and hears the keys at the same moment. The guard who comes
/// looks for both hostages (GuardTeam): whoever is not in the cell is run after.
/// </summary>
public class SharedCellCheck : NetworkBehaviour
{
    [Networked] private NetworkBool HaveStarted { get; set; }
    [Networked] private float SecondsToNextCheck { get; set; }

    private CellRounds rounds;

    public override void Spawned()
    {
        rounds = FindAnyObjectByType<CellRounds>();
    }

    public override void FixedUpdateNetwork()
    {
        if (rounds != null)
        {
            HaveStarted = rounds.HaveStarted;
            SecondsToNextCheck = rounds.SecondsToNextCheck;
        }
    }

    public override void Render()
    {
        if (rounds != null && !HasStateAuthority)
        {
            rounds.ShowFromFar(HaveStarted, SecondsToNextCheck);
        }
    }
}
