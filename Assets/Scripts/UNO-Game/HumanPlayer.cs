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
        if (!CanPlayCard(cardToPlay))
        {
            Debug.LogWarning("Invalid card played by human");
            return;
        }
        if (cardToPlay.IsWild)
        {
            GameManager.Instance.GetUIManager().ShowWildColorChooser(cardToPlay);
        }
        else
        {
            if (PlayCard(cardToPlay))
            {
                GameManager.Instance.ProcessPlayedCard(this, cardToPlay, cardToPlay.Color);
            }
        }
        GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);
        GameManager.Instance.GetUIManager().SetHumanPlayerMadeMove(true);
    }

    public void DrawCardAction()
    {
        Card drawnCard = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            GameManager.Instance.GetUIManager().DisplayDialogue($"{Name} drew a card");
            GameManager.Instance.GetUIManager().UpdatePlayerHandDisplay(this);
            GameManager.Instance.GetUIManager().SetHumanPlayerMadeMove(true);
        }
    }
}