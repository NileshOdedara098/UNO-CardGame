// DeckManager.cs
using System.Collections.Generic;
using UnityEngine;
using System.Linq; // Added for LINQ methods like ToList()
using Random = UnityEngine.Random; // Clarify Random usage for shuffling

public class DeckManager : MonoBehaviour
{
    public static DeckManager Instance { get; private set; }

    [SerializeField] private CardDatabase cardDatabase;
    private List<Card> deck = new List<Card>();
    private List<Card> discardPile = new List<Card>();

    public List<Card> Deck => deck; // Public accessor for current deck state (read-only recommended)
    public List<Card> DiscardPile => discardPile; // Public accessor for discard pile (read-only recommended)
    public Card TopDiscardCard => discardPile.Count > 0 ? discardPile[^1] : null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void InitializeDeck()
    {
        deck = cardDatabase.CreateFullDeck();
        // Initialize wild cards with default color
        foreach (Card card in deck)
        {
            if (card.IsWild)
            {
                card.ChangeColor("Black"); // Or your default color
            }
        }
        ShuffleDeck();
        Debug.Log($"Deck initialized with {deck.Count} cards.");
    }

    public Card DrawCard()
    {
        if (deck.Count == 0)
        {
            ResetDeckFromDiscard();
        }
        if (deck.Count == 0)
        {
            Debug.LogWarning("No cards left to draw!");
            return null; // Safety check
        }

        Card drawnCard = deck[0];
        deck.RemoveAt(0);
        Debug.Log($"Drew {drawnCard.Color} {drawnCard.Number}. Deck size: {deck.Count}");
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
        if (discardPile.Count <= 1) // If only the top card is left (or empty), cannot reset
        {
            Debug.LogWarning("Discard pile too small to reset deck.");
            return;
        }

        // Take all but the top card from discard pile, move to deck, and shuffle
        Card topCard = discardPile[^1];
        deck = discardPile.Take(discardPile.Count - 1).ToList();
        discardPile.Clear();
        discardPile.Add(topCard); // Put the top card back on discard pile

        ShuffleDeck();
        Debug.Log($"Deck reset from discard pile. New deck size: {deck.Count}");
    }
}