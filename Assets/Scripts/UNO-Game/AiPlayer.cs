using UnityEngine;
using System.Linq;
using System.Collections;
using System;

public class AiPlayer : PlayerBase
{
    private IAiStrategy currentStrategy;

    public AiPlayer(string playerName) : base(playerName) { }

    // AiPlayer.cs
    public override void TakeTurn()
    {
        currentStrategy = GetBestStrategy();

        // Add visual delay before execution
        Action executeAction = () => currentStrategy.ExecuteTurn(this);
        GameManager.Instance.StartCoroutine(DelayedExecution(1.5f, executeAction));
    }

    private IEnumerator DelayedExecution(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action.Invoke();
    }

    private IAiStrategy GetBestStrategy()
    {
        Card topDiscard = GameManager.Instance.GetDeckManager().TopDiscardCard;

        if (topDiscard == null) return new DrawCardStrategy();

        if (CanPlayOn(topDiscard))
        {
            return Hand.Exists(c => c.IsWild)
                ? new WildCardStrategy()
                : new ColorMatchStrategy();
        }
        return new DrawCardStrategy();
    }

    // Add this method to fix the error
    public string ChooseMostCommonColor()
    {
        var colorCounts = Hand
            .Where(c => !c.IsWild)
            .GroupBy(c => c.Color)
            .OrderByDescending(g => g.Count());

        return colorCounts.FirstOrDefault()?.Key ?? "Red"; // Default color if no colored cards
    }

    public void PlayCard(Card card)
    {
        if (base.PlayCard(card)) // Use base method
        {
            GameManager.Instance.ProcessPlayedCard(this, card);
        }
    }

    public void DrawCard()
    {
        Card drawnCard = GameManager.Instance.GetDeckManager().DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            GameManager.Instance.ProcessAiDrawCard(this);
        }
    }
}