using UnityEngine;
using System.Collections;
using System.Linq;
using System;

public class AiPlayer : PlayerBase
{
    internal IAiStrategy currentStrategy;
    public bool HasCompletedTurn { get; private set; }

    public AiPlayer(string playerName) : base(playerName) { }

    public override void TakeTurn()
    {
        HasCompletedTurn = false;
        currentStrategy = GetBestStrategy();

        if (GameManager.Instance == null)
        {
            currentStrategy?.ExecuteTurn(this);
            HasCompletedTurn = true;
            return;
        }

        Action executeAction = () =>
        {
            if (GameManager.Instance != null && GameManager.Instance.IsMatchActive)
            {
                currentStrategy?.ExecuteTurn(this);
            }
            HasCompletedTurn = true;
        };

        GameManager.Instance.StartCoroutine(DelayedExecution(1.0f, executeAction));
    }

    private IEnumerator DelayedExecution(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
    }

    internal IAiStrategy GetBestStrategy()
    {
        if (GameManager.Instance != null)
        {
            var penaltyType = GameManager.Instance.pendingPenaltyType;
            if (GameManager.Instance.PendingDrawCount > 0 &&
                penaltyType != CardType_UNO.Number &&
                HasStackableCard(penaltyType))
            {
                return new StackPenaltyStrategy();
            }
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
        var topColor = Hand
            .Where(c => c != null && !c.IsWild && !string.IsNullOrEmpty(c.Color))
            .GroupBy(c => c.Color)
            .Select(g => new { Color = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .FirstOrDefault();

        return topColor?.Color ?? "Red";
    }

    public void PlayCard(Card card)
    {
        if (card == null) return;

        bool isStackPlay = GameManager.Instance != null &&
                           GameManager.Instance.PendingDrawCount > 0 &&
                           RuleEngine.CanStackPenalty(card, GameManager.Instance.pendingPenaltyType);

        if (!isStackPlay && !CanPlayCard(card))
        {
            Debug.LogWarning($"{Name} tried to play invalid card: {card.Color} {card.Number}");
            DrawCard();
            return;
        }

        if (base.PlayCard(card))
        {
            if (GameManager.Instance == null) return;

            string chosenColor = card.IsWild ? ChooseMostCommonColor() : card.Color;
            GameManager.Instance.ProcessPlayedCard(this, card, chosenColor);
        }
    }

    public void DrawCard()
    {
        if (GameManager.Instance == null) return;

        var deck = GameManager.Instance.GetDeckManager();
        var ui = GameManager.Instance.GetUIManager();
        if (deck == null) return;

        Card drawnCard = deck.DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            ui?.DisplayDialogue($"{Name} drew a card");

            if (CanPlayCard(drawnCard))
            {
                PlayCard(drawnCard);
            }
        }
        else
        {
            ui?.DisplayDialogue($"{Name} has no cards to draw.");
        }
    }
}
