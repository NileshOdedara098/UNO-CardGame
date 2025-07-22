using UnityEngine;
using System.Collections;
using System.Linq;
using System;

public class AiPlayer : PlayerBase
{
    internal IAiStrategy currentStrategy;

    public AiPlayer(string playerName) : base(playerName) { }

    public override void TakeTurn()
    {
        currentStrategy = GetBestStrategy();
        Action executeAction = () => currentStrategy.ExecuteTurn(this);
        GameManager.Instance.StartCoroutine(DelayedExecution(1.5f, executeAction));
    }

    private IEnumerator DelayedExecution(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action.Invoke();
    }

    internal IAiStrategy GetBestStrategy()
    {
        var topDiscard = GameManager.Instance.GetDeckManager().TopDiscardCard;
        var penaltyType = GameManager.Instance.pendingPenaltyType;
        if (penaltyType != CardType_UNO.Number &&
            ((IPlayer)this).HasStackableCard(penaltyType))
        {
            return new StackPenaltyStrategy();
        }

        var playableCards = Hand.Where(c => CanPlayCard(c)).ToList();
        if (playableCards.Count == 0)
            return new DrawCardStrategy();

        var nonWild = playableCards.Where(c => !c.IsWild).ToList();
        if (nonWild.Count > 0)
            return new ColorMatchStrategy();

        return new WildCardStrategy();
    }

    public string ChooseMostCommonColor()
    {
        var colorCounts = Hand
            .GroupBy(c => c.IsWild ? "Wild" : c.Color)
            .Select(g => new
            {
                Color = g.Key,
                Count = g.Key == "Wild" ? g.Count() / 2 : g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        var nonWild = colorCounts.FirstOrDefault(x => x.Color != "Wild");
        return nonWild?.Color ?? "Red";
    }

    public void PlayCard(Card card)
    {
        if (!CanPlayCard(card))
        {
            Debug.LogWarning($"{Name} tried to play invalid card: {card.Color} {card.Number}");
            DrawCard();
            return;
        }

        if (card.Type == CardType_UNO.Wild_DrawFour &&
            !RuleEngine.IsValidWildDrawFour(this, GameManager.Instance.TopDiscardCard, GameManager.Instance.CurrentColor))
        {
            Debug.LogWarning("AI attempted invalid +4");
            DrawCard();
            return;
        }

        if (base.PlayCard(card))
        {
            if (card.IsWild)
            {
                string chosenColor = ChooseMostCommonColor();
                GameManager.Instance.ProcessPlayedCard(this, card, chosenColor);
            }
            else
            {
                GameManager.Instance.ProcessPlayedCard(this, card, card.Color);
            }
        }
    }

    public void DrawCard()
    {
        Card drawnCard = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            GameManager.Instance.GetUIManager().DisplayDialogue($"{Name} drew a card");
            GameManager.Instance.GetUIManager().UpdatePlayerCardCount(this);
        }
    }
}