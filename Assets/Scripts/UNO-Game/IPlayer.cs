using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IPlayer
{
    string Name { get; }
    int CardsLeft { get; }
    void TakeTurn();
    void AddCard(Card card);
    List<Card> Hand { get; }

    bool CanPlayCard(Card card);

    bool HasStackableCard(CardType_UNO penaltyType);

    List<Card> GetPlayableCards();
}

public abstract class PlayerBase : IPlayer
{
    public string Name { get; protected set; }
    public int CardsLeft => hand.Count;
    public bool SkipStatus { get; set; }
    public List<Card> Hand => hand;

    protected List<Card> hand = new List<Card>();

    public PlayerBase(string name)
    {
        Name = name;
    }

    public abstract void TakeTurn();

    public void AddCard(Card card)
    {
        if (card == null) return;
        hand.Add(card);
        if (GameManager.Instance != null && GameManager.Instance.GetUIManager() != null)
        {
            GameManager.Instance.GetUIManager().UpdatePlayerCardCount(this);
        }
    }

    public List<Card> GetPlayableCards()
    {
        Card topDiscard = GameManager.Instance != null ? GameManager.Instance.TopDiscardCard : null;
        string currentColor = GameManager.Instance != null ? GameManager.Instance.CurrentColor : string.Empty;
        return GetPlayableCards(topDiscard, currentColor);
    }

    public List<Card> GetPlayableCards(Card topCard, string currentColor)
    {
        return Hand.Where(c => RuleEngine.CanPlay(c, topCard, currentColor)).ToList();
    }

    public bool PlayCard(Card card)
    {
        if (card != null && hand.Remove(card))
        {
            if (GameManager.Instance != null && GameManager.Instance.GetUIManager() != null)
            {
                GameManager.Instance.GetUIManager().UpdatePlayerCardCount(this);
            }
            return true;
        }
        Debug.LogError($"{Name} tried to play card not in hand: {card?.Color} {card?.Number}");
        return false;
    }

    public bool HasStackableCard(CardType_UNO penaltyType)
    {
        PenaltyStackingRule rule = GameManager.Instance != null
            ? GameManager.Instance.ActiveStackingRule
            : PenaltyStackingRule.Matching;
        return HasStackableCard(penaltyType, rule);
    }

    public bool HasStackableCard(CardType_UNO penaltyType, PenaltyStackingRule rule)
    {
        return Hand.Any(c => RuleEngine.CanStackPenalty(c, penaltyType, rule));
    }

    public void SortHand()
    {
        if (hand == null || hand.Count <= 1) return;

        var sorted = hand
            .OrderBy(GetColorSortOrder)
            .ThenBy(c => c == null ? int.MaxValue : c.Number)
            .ToList();

        hand.Clear();
        hand.AddRange(sorted);
    }

    private static int GetColorSortOrder(Card card)
    {
        if (card == null) return 6;
        if (string.Equals(card.Color, "Red", StringComparison.OrdinalIgnoreCase)) return 0;
        if (string.Equals(card.Color, "Green", StringComparison.OrdinalIgnoreCase)) return 1;
        if (string.Equals(card.Color, "Blue", StringComparison.OrdinalIgnoreCase)) return 2;
        if (string.Equals(card.Color, "Yellow", StringComparison.OrdinalIgnoreCase)) return 3;
        if (string.Equals(card.Color, "Wild", StringComparison.OrdinalIgnoreCase) || card.IsWild) return 4;
        return 5;
    }

    public bool CanPlayCard(Card card)
    {
        Card topDiscard = GameManager.Instance != null ? GameManager.Instance.TopDiscardCard : null;
        string currentColor = GameManager.Instance != null ? GameManager.Instance.CurrentColor : string.Empty;
        return CanPlayCard(card, topDiscard, currentColor);
    }

    public bool CanPlayCard(Card card, Card topCard, string currentColor)
    {
        return RuleEngine.CanPlay(card, topCard, currentColor);
    }
}
