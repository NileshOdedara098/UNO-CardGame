using UnityEngine;

public class HumanPlayer : PlayerBase 
{    
    public HumanPlayer(string name) : base(name) { } // Call base constructor
   
    public override void TakeTurn() // Implements IPlayer.TakeTurn
    {
        Debug.Log($"{Name}'s turn. Please select a card to play or draw.");       
    }

    public void PlaySelectedCard(Card cardToPlay)
    {
        if (PlayCard(cardToPlay)) // Use base method
        {
            GameManager.Instance.ProcessPlayedCard(this, cardToPlay);
        }
    }

    public void DrawCardAction()
    {
        Card drawn = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawn != null)
        {
            AddCard(drawn);
            GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);
        }
    }

}