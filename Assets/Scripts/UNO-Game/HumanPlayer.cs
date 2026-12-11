using UnityEngine;

public class HumanPlayer : PlayerBase
{
    public bool HasDrawnThisTurn { get; private set; }
    public Card DrawnPlayableCard { get; private set; }

    public HumanPlayer(string name) : base(name) { }

    public void ResetTurnState()
    {
        HasDrawnThisTurn = false;
        DrawnPlayableCard = null;
    }

    public override void TakeTurn()
    {
        Debug.Log($"{Name}'s turn. Please select a card to play or draw.");
    }

    public void PlaySelectedCard(Card cardToPlay)
    {
        if (cardToPlay == null || GameManager.Instance == null) return;

        var ui = GameManager.Instance.GetUIManager();
        bool inPenalty = GameManager.Instance.PendingDrawCount > 0;

        if (inPenalty)
        {
            if (!RuleEngine.CanStackPenalty(cardToPlay, GameManager.Instance.pendingPenaltyType, GameManager.Instance.ActiveStackingRule))
            {
                Debug.LogWarning("Invalid stack card played by human");
                return;
            }
        }
        else
        {
            if (HasDrawnThisTurn && DrawnPlayableCard != null && !ReferenceEquals(cardToPlay, DrawnPlayableCard))
            {
                Debug.LogWarning("Only the drawn playable card can be played this turn.");
                return;
            }

            if (!CanPlayCard(cardToPlay))
            {
                Debug.LogWarning("Invalid card played by human");
                return;
            }
        }

        if (cardToPlay.IsWild)
        {
            if (ui != null) ui.ShowWildColorChooser(cardToPlay);
        }
        else if (PlayCard(cardToPlay))
        {
            HasDrawnThisTurn = false;
            DrawnPlayableCard = null;
            if (ui != null)
            {
                ui.SetEndTurnButtonActive(false);
                ui.HidePenaltyChoicePanel();
            }

            GameManager.Instance.ProcessPlayedCard(this, cardToPlay, cardToPlay.Color);

            if (ui != null)
            {
                ui.SetDrawDeckButtonInteractable(false);
                ui.DisablePlayerHand();
                ui.SetHumanPlayerMadeMove(true);
            }
        }
    }

    public void ClearDrawnCardState()
    {
        HasDrawnThisTurn = false;
        DrawnPlayableCard = null;
    }

    public void DrawCardAction()
    {
        if (GameManager.Instance == null || HasDrawnThisTurn) return;

        var deck = GameManager.Instance.GetDeckManager();
        var ui = GameManager.Instance.GetUIManager();
        if (deck == null || ui == null) return;

        Card drawnCard = deck.DrawCard();
        HasDrawnThisTurn = true;

        if (drawnCard == null)
        {
            DrawnPlayableCard = null;
            ui.DisplayDialogue("No cards left to draw!");
            ui.SetEndTurnButtonActive(false);
            ui.SetHumanPlayerMadeMove(true);
            return;
        }

        AddCard(drawnCard);
        GameManager.Instance.PlayDrawSfx();
        if (CardsLeft >= 2)
        {
            GameManager.Instance.ResetUnoStatus(this);
        }

        if (CanPlayCard(drawnCard))
        {
            DrawnPlayableCard = drawnCard;
            ui.DisplayDialogue($"{Name} drew a playable card! Play it or End Turn.");
            ui.UpdatePlayerHandDisplay(this, null, drawnCard);
            ui.SetEndTurnButtonActive(true);
            ui.SetDrawDeckButtonInteractable(false);
            ui.SetUnoButtonActive(CardsLeft == 2);
            ui.SetHumanPlayerMadeMove(false);
        }
        else
        {
            DrawnPlayableCard = null;
            ui.DisplayDialogue($"{Name} drew a card");
            ui.SetEndTurnButtonActive(false);
            ui.SetUnoButtonActive(false);
            ui.SetDrawDeckButtonInteractable(false);
            ui.UpdatePlayerHandDisplay(this);
            ui.DisablePlayerHand();
            ui.SetHumanPlayerMadeMove(true);
        }
    }
}
