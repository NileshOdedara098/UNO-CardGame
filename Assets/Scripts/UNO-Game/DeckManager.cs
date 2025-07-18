// DeckManager.cs
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Random = UnityEngine.Random;

public class DeckManager : MonoBehaviour
{
    private List<Card> deck = new List<Card>();
    private List<Card> discardPile = new List<Card>();

    public List<Card> Deck => deck;
    public List<Card> DiscardPile => discardPile;
    public Card TopDiscardCard => discardPile.Count > 0 ? discardPile[^1] : null;

    public void InitializeDeck()
    {
        deck = GameManager.Instance.CardDB.CreateFullDeck();        
        ShuffleDeck();
        Debug.Log($"Deck initialized with {deck.Count} cards.");
    }

    public Card DrawCard()
    {
        if (deck.Count == 0)
        {
            ResetDeckFromDiscard();
            if (deck.Count == 0)
            {
                Debug.LogError("Deck is empty after reset attempt");
                return null;
            }
        }

        Card drawnCard = deck[0];
        deck.RemoveAt(0);
        Debug.Log($"{drawnCard.Color} {drawnCard.Number} drawn");
        return drawnCard;
    }

    public void DiscardCard(Card card)
    {
        if (card == null) return;
        discardPile.Add(card);
        Debug.Log($"Discarded {card.Color} {card.Number}. Discard pile size: {discardPile.Count}");
    }

    private void ShuffleDeck()
    {
        // Fisher-Yates shuffle implementation
        int n = deck.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            Card value = deck[k];
            deck[k] = deck[n];
            deck[n] = value;
        }
        Debug.Log("Deck shuffled.");
    }

    private void ResetDeckFromDiscard()
    {
        if (discardPile.Count <= 1)
        {
            Debug.LogWarning("Discard pile too small to reset deck.");
            return;
        }

        // Take all but the top card from discard pile
        Card topCard = discardPile[^1];
        deck = discardPile.Take(discardPile.Count - 1).ToList();
        
        discardPile.Clear();
        discardPile.Add(topCard);

        ShuffleDeck();
        Debug.Log($"Deck reset from discard pile. New deck size: {deck.Count}");
    }
}