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
        discardPile.Clear();
        if (GameManager.Instance != null && GameManager.Instance.CardDB != null)
        {
            deck = GameManager.Instance.CardDB.CreateFullDeck();
        }
        else
        {
            deck = new List<Card>();
        }
        Shuffle(deck);
        Debug.Log($"Deck initialized with {deck.Count} cards.");
    }

    public void InitializeDeck(IEnumerable<Card> cards)
    {
        discardPile.Clear();
        deck = cards != null ? new List<Card>(cards) : new List<Card>();
    }

    public void ClearPiles()
    {
        deck.Clear();
        discardPile.Clear();
    }

    public Card DrawCard()
    {
        if (deck.Count == 0)
        {
            ResetDeckFromDiscard();
            if (deck.Count == 0)
            {
                Debug.LogWarning("Deck is empty after reset attempt.");
                return null;
            }
        }

        Card drawnCard = deck[0];
        deck.RemoveAt(0);
        return drawnCard;
    }

    public void DiscardCard(Card card)
    {
        if (card == null) return;
        discardPile.Add(card);
    }

    public static void Shuffle<T>(List<T> list)
    {
        if (list == null) return;
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
    
    public void ResetDeckFromDiscard()
    {
        if (discardPile.Count <= 1) return;

        Card topCard = discardPile[discardPile.Count - 1];
        List<Card> toReshuffle = discardPile.GetRange(0, discardPile.Count - 1);
        deck.AddRange(toReshuffle);
        discardPile.Clear();
        discardPile.Add(topCard);
        Shuffle(deck);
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

        if (GameManager.Instance == null || GameManager.Instance.CardDB == null || GameManager.Instance.GetUIManager() == null)
        {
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
        if (cardObj == null || card == null)
        {
            Debug.LogError("Attempted to configure view for null card or object");
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.CardDB == null)
        {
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
        if (GameManager.Instance == null || GameManager.Instance.CardDB == null) return null;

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
