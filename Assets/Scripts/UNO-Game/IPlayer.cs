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
        return Hand.Any(c => RuleEngine.CanStackPenalty(c, penaltyType));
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
