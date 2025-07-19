using UnityEngine;

public class HumanPlayer : PlayerBase 
{    
    public HumanPlayer(string name) : base(name) { } 
   
    public override void TakeTurn() 
    {
        Debug.Log($"{Name}'s turn. Please select a card to play or draw.");       
    }

    public void PlaySelectedCard(Card cardToPlay)
    {
        if (PlayCard(cardToPlay))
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
            GameManager.Instance.GetUIManager().DisplayDialogue($"{Name} drew a card");
            GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);

            // Check if drawn card is playable
            if (drawn.IsPlayable())
            {
                GameManager.Instance.GetUIManager().DisplayDialogue(
                    $"Play {drawn.Color} {drawn.Number}?");                
            }
            else
            {
                // End turn if not playable
                GameManager.Instance.GetUIManager().SetHumanPlayerMadeMove(true);
            }
        }
    }

}