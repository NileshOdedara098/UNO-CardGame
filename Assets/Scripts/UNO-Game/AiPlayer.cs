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
        Card topDiscard = GameManager.Instance.GetDeckManager().TopDiscardCard;
        if (topDiscard == null) return new DrawCardStrategy();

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
        // Include wild cards in the count but with reduced weight
        var colorCounts = Hand
            .GroupBy(c => c.IsWild ? "Wild" : c.Color)
            .Select(g => new {
                Color = g.Key,
                Count = g.Key == "Wild" ? g.Count() / 2 : g.Count()  // Reduce wild card weight
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        // Prefer non-wild colors if possible
        var nonWild = colorCounts.FirstOrDefault(x => x.Color != "Wild");
        return nonWild?.Color ?? "Red";
    }

    public void PlayCard(Card card)
    {
        // Add validation to ensure card is playable
        if (!CanPlayCard(card))
        {
            Debug.LogWarning($"{Name} tried to play invalid card: {card.Color} {card.Number}");
            DrawCard();
            return;
        }

        if (base.PlayCard(card))
        {
            // Only set color for wild cards
            if (card.IsWild)
            {
                string chosenColor = ChooseMostCommonColor();
                GameManager.Instance.ProcessPlayedCard(this, card, chosenColor);
            }
            else
            {
                GameManager.Instance.ProcessPlayedCard(this, card);
            }
        }
    }

    public void DrawCard()
    {
        Card drawnCard = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            // Directly update UI instead of going through GameManager
            GameManager.Instance.GetUIManager().DisplayDialogue($"{Name} drew a card");
            GameManager.Instance.GetUIManager().UpdatePlayerCardCount(this);
        }
    }
}