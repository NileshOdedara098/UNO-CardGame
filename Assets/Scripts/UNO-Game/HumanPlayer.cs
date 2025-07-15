using System.Collections.Generic;
using UnityEngine;
// Removed UnityEngine.UI as UI logic is external

public class HumanPlayer : PlayerBase // Inherit from PlayerBase
{
    // Removed playedWild, drew as these are likely internal state managed by game flow or UI
    // bool drew = false; // Moved to game flow or local turn state if needed

    public HumanPlayer(string name) : base(name) { } // Call base constructor

    // This method orchestrates the human player's turn,
    // but actual UI interaction (selecting a card, drawing)
    // should be handled by a UIManager listening for the current player's turn.
    public override void TakeTurn() // Implements IPlayer.TakeTurn
    {
        Debug.Log($"{Name}'s turn. Please select a card to play or draw.");
        // The UIManager would enable human player's UI interaction at this point.
        // This method signals the start of the human player's decision phase.
        // Actual playing/drawing will happen via UI callbacks (e.g., UIManager calls a method on GameManager).
    }

    public void PlaySelectedCard(Card cardToPlay)
    {
        if (hand.Contains(cardToPlay))
        {
            hand.Remove(cardToPlay);
            // NOTIFY GAME FLOW MANAGER
            GameManager.Instance.ProcessPlayedCard(this, cardToPlay);
        }
    }

    public void DrawCardAction()
    {
        Card drawn = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawn != null)
        {
            AddCard(drawn);
            // UPDATE UI IMMEDIATELY
            GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);
        }
    }
    
}