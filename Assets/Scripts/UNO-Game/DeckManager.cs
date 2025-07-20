using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Random = UnityEngine.Random;

public class DeckManager : MonoBehaviour
{
    #region Variables  

    private List<Card> deck = new List<Card>();
    private List<Card> discardPile = new List<Card>();
    public List<Card> Deck => deck;
    public List<Card> DiscardPile => discardPile;
    public Card TopDiscardCard => discardPile.Count > 0 ? discardPile[discardPile.Count - 1] : null;

    #endregion    

    #region Deck Management Methods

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
        var topCard = discardPile.Last();
        var toReshuffle = discardPile.Take(discardPile.Count - 1).ToList();
        deck.AddRange(toReshuffle);
        discardPile.Clear();
        discardPile.Add(topCard);
        ShuffleDeck();
    }

    #endregion

    #region Card Creation and Management Methods

    public GameObject CreateCardView(Card card, Transform parent)
    {
        if (card == null)
        {
            Debug.LogError("Attempted to create view for null card");
            return null;
        }

        CardData_UNO data = GameManager.Instance.CardDB.GetCardData(card.Number, card.Color);
        if (data == null)
        {
            Debug.LogError($"CardData for {card.Color} {card.Number} {card.Type} not found!");
            return null;
        }

        GameObject cardObj = Instantiate(GameManager.Instance.GetUIManager().cardPrefab, parent);
        ConfigureCardView(cardObj, card, data);
        return cardObj;
    }

    public void ConfigureCardView(GameObject cardObj, Card card)
    {
        if (card == null)
        {
            Debug.LogError("Attempted to configure view for null card");
            return;
        }

        CardData_UNO data = GameManager.Instance.CardDB.GetCardData(card.Number, card.Color);
        if (data == null)
        {
            Debug.LogError($"CardData for {card.Color} {card.Number} {card.Type} not found!");
            return;
        }

        ConfigureCardView(cardObj, card, data);
    }

    private void ConfigureCardView(GameObject cardObj, Card card, CardData_UNO data)
    {
        Card_UI cardUI = cardObj.GetComponent<Card_UI>();
        if (cardUI == null) return;

        // Initialize values with defaults
        string middleText = "";
        Color middleColor = data.colorTint;
        string cornerText = data.CornerDisplay;
        Sprite cornerImage = null;
        Sprite middleImageSprite = null;

        // Check for card type
        if (card.Type == CardType_UNO.Number)
        {
            middleText = card.Number.ToString();
        }
        else if (card.Type != CardType_UNO.DrawTwo && card.Type != CardType_UNO.Wild_DrawFour)
        {
            cornerImage = GetActionSprite(card.Type);
            middleImageSprite = cornerImage;
        }
        else
        {
            middleImageSprite = GetActionSprite(card.Type);
        }

        // Wild cards always use white tint
        if (card.IsWild)
        {
            middleColor = Color.white;
        }

        cardUI.InitializeCardData(
            cardBgImage: data.sprite,
            middleImageColor: middleColor,
            cornerText: cornerText,
            middleImageSizeDelta: card.Type == CardType_UNO.Wild_ColorChange ? new Vector2(200f, 200f) : new Vector2(100f, 100f),
            middleText: middleText,
            cornerImage: cornerImage,
            middleImageSprite: middleImageSprite
        );
    }

    public Sprite GetActionSprite(CardType_UNO type)
    {
        return type switch
        {
            CardType_UNO.Skip => GameManager.Instance.CardDB.SkipSignSprite,
            CardType_UNO.Reverse => GameManager.Instance.CardDB.ReverseSignSprite,
            CardType_UNO.Wild_ColorChange => GameManager.Instance.CardDB.ColorChangeSprite,
            CardType_UNO.DrawTwo => GameManager.Instance.CardDB.DrawTwoCardsSprite,
            CardType_UNO.Wild_DrawFour => GameManager.Instance.CardDB.DrawFourCardsSprite,
            _ => null
        };
    }

    #endregion

}