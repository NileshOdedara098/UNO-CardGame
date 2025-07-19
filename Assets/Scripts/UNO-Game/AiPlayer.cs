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
            .Where(c => !c.IsWild)
            .GroupBy(c => c.Color)
            .OrderByDescending(g => g.Count());

        return colorCounts.FirstOrDefault()?.Key ?? "Red"; // Default color if no colored cards
    }

    public void PlayCard(Card card)
    {
        if (base.PlayCard(card))
        {
            if (card.IsWild)
            {
                string newColor = ChooseMostCommonColor();
                GameManager.Instance.SetWildColor(newColor);
            }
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