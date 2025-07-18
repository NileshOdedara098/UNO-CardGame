using UnityEngine;

public class CardManager : MonoBehaviour
{
    public static CardManager Instance { get; private set; }    

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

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

        GameObject cardObj = Instantiate(data.prefab, parent);
        ConfigureCardView(cardObj, card, data);
        return cardObj;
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
        else if (card.Type != CardType_UNO.Wild_DrawTwo && card.Type != CardType_UNO.Wild_DrawFour)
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
            CardType_UNO.Wild_DrawTwo => GameManager.Instance.CardDB.DrawTwoCardsSprite,
            CardType_UNO.Wild_DrawFour => GameManager.Instance.CardDB.DrawFourCardsSprite,
            _ => null
        };
    }

}