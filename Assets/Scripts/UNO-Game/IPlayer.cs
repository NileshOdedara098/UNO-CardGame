// IPlayer.cs - Better interface naming
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IPlayer
{
    string Name { get; }
    int CardsLeft { get; }
    void TakeTurn();
    void AddCard(Card card);
    // Add skipStatus if it's a common player state, or move to PlayerBase
    bool SkipStatus { get; set; } // Changed to property for consistency
    List<Card> Hand { get; } // Added to allow external access to player hand for UI/AI

    public bool CanPlayCard(Card card)
    {
        Card topCard = GameManager.Instance.GetDeckManager()?.TopDiscardCard;
        return card.Color == GameManager.Instance.CurrentColor
            || card.Number == topCard.Number
            || card.IsWild;
    }
}

// PlayerBase.cs - Abstract base class
public abstract class PlayerBase : IPlayer
{
    public string Name { get; protected set; }
    public int CardsLeft => hand.Count;
    public bool SkipStatus { get; set; } // Implemented from IPlayer
    public List<Card> Hand => hand; // Public accessor for hand

    protected List<Card> hand = new List<Card>();

    public PlayerBase(string name)
    {
        Name = name;
    }

    public abstract void TakeTurn();

    public void AddCard(Card card)
    {
        hand.Add(card);
    }

    protected bool HasMatchingColorCard(string color)
    {
        return hand.Exists(c => c.Color == color);
    }

    protected bool HasWildCard()
    {
        return hand.Exists(c => c.IsWild);
    }

    public bool CanPlayOn(Card discardCard)
    {
        return hand.Exists(c =>
            c.Color == discardCard.Color ||
            c.Number == discardCard.Number ||
            c.IsWild);
    }

    public List<Card> GetPlayableCards(Card discardCard)
    {
        return hand.Where(c =>
            c.Color == discardCard.Color ||
            c.Number == discardCard.Number ||
            c.IsWild).ToList();
    }

    public bool HasCard(Card card) => hand.Contains(card);

    public bool HasCardMatching(Card discardCard)
    {
        return hand.Exists(c =>
            c.Color == discardCard.Color ||
            c.Number == discardCard.Number ||
            c.IsWild);
    }

    public Card GetBestPlayableCard(Card discardCard)
    {
        return hand.FirstOrDefault(c =>
            c.Color == discardCard.Color &&
            c.Number == discardCard.Number) ??
               hand.FirstOrDefault(c => c.Color == discardCard.Color) ??
               hand.FirstOrDefault(c => c.IsWild);
    }

    public bool PlayCard(Card card)
    {
        if (hand.Remove(card))
        {
            return true;
        }
        Debug.LogError($"{Name} tried to play card not in hand: {card.Color} {card.Number}");
        var UIRef = GameManager.Instance.GetUIManager().aiPlayerProfiles.Find(x => x.AIPlayerNamesTexts.text == Name);
        UIRef.AIPlayerHandTexts.text = CardsLeft.ToString();
        return false;
    }

    public bool CanPlayCard(Card card)
    {
        var deckManager = GameManager.Instance?.GetDeckManager();
        Card topCard = deckManager?.TopDiscardCard;

        if (topCard == null)
            return false; // Or true, depending on your game logic

        return card.Color == GameManager.Instance.CurrentColor
            || card.Number == topCard.Number
            || card.IsWild;
    }

}