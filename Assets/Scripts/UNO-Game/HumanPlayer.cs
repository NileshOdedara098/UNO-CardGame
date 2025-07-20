using UnityEngine;

public class HumanPlayer : PlayerBase
{
    public HumanPlayer(string name) : base(name) { }

    public override void TakeTurn()
    {
        Debug.Log($"{Name}'s turn. Please select a card to play or draw.");
        GameManager.Instance.GetUIManager().EnableEndTurnButton(true);
    }

    public void PlaySelectedCard(Card cardToPlay)
    {
        if (PlayCard(cardToPlay))  // This removes card from hand
        {
            if (cardToPlay.IsWild)
            {                
                GameManager.Instance.GetUIManager().SetPendingWildCard(cardToPlay);
                GameManager.Instance.GetUIManager().ShowWildColorChooser();
            }
            else
            {
                // Non-wild cards process immediately
                GameManager.Instance.ProcessPlayedCard(this, cardToPlay);
            }
        }
    }

    public void DrawCardAction()
    {
        Card drawnCard = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            GameManager.Instance.GetUIManager().DisplayDialogue($"{Name} drew a card");
            GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);

            // Remove auto-play logic completely
            GameManager.Instance.GetUIManager().SetHumanPlayerMadeMove(true);
        }
    }
}