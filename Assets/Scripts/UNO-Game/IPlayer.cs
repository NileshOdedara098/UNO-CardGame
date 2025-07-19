using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IPlayer
{
    string Name { get; }
    int CardsLeft { get; }
    void TakeTurn();
    void AddCard(Card card);

    bool SkipStatus { get; set; }
    List<Card> Hand { get; }

    public bool CanPlayCard(Card card)
    {
        Card topCard = GameManager.Instance.GetDeckManager()?.TopDiscardCard;
        if (topCard == null) return false;

        return card.Color == GameManager.Instance.CurrentColor
            || card.Number == topCard.Number
            || card.Color == topCard.Color
            || card.IsWild;
    }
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
            c.Color == GameManager.Instance.CurrentColor ||
            c.Number == discardCard.Number ||
            c.Color == discardCard.Color ||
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
            var UIRef = GameManager.Instance.GetUIManager().PlayerProfiles.Find(x => x.PlayerNamesTexts.text.Equals(Name));
            UIRef.PlayerHandTexts.text = CardsLeft.ToString();
            return true;
        }
        Debug.LogError($"{Name} tried to play card not in hand: {card.Color} {card.Number}");
        return false;
    }

    public bool CanPlayCard(Card card)
    {
        Card topCard = GameManager.Instance.GetDeckManager()?.TopDiscardCard;
        if (topCard == null) return false;

        return card.Color == GameManager.Instance.CurrentColor
            || card.Number == topCard.Number
            || card.Color == topCard.Color
            || card.IsWild;
    }

}