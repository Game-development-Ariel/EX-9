using UnityEngine;

/// <summary>
/// What the guards of this computer know about the game for two. The game for two (SharedDay) fills it in,
/// and the guards never know about the network. With one player nobody fills it in, and nothing changes.
/// </summary>
public interface ISecondHostage
{
    /// <summary>True when the guards of this level think on the other player's computer, and here they are only shown.</summary>
    bool GuardsThinkElsewhere { get; }

    /// <summary>True while a second hostage is in the room.</summary>
    bool IsThere { get; }

    /// <summary>Where the second hostage stands.</summary>
    Vector3 Place { get; }

    /// <summary>True while he is in the cell, where a prisoner should be.</summary>
    bool IsInCell { get; }

    /// <summary>True while he is behind the wall of the cell: in the shaft or in the tunnel.</summary>
    bool IsBehindTheWall { get; }

    /// <summary>True while his work or his lamp gives him away in the tunnel.</summary>
    bool IsNoticedInTheTunnel { get; }

    /// <summary>True while he moves the stones in the wall of the cell.</summary>
    bool IsMovingStones { get; }

    /// <summary>A guard who is busy because of him: the second hostage is told what he understands about it.</summary>
    void TellThought(string words, float seconds);

    /// <summary>A guard who is only shown here noticed the hostage of this computer: the computer where he thinks is told.</summary>
    void TellClue(GuardBrain guard, GuardClue clue);

    /// <summary>A guard of this computer has the second hostage. He is told, with the reason.</summary>
    void TellHeWasCaught(string reason);

    /// <summary>A camera saw the hostage of this computer, and the guards think elsewhere: they are told.</summary>
    void TellCameraSawMe();
}
