using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Card_UI : MonoBehaviour
{
    #region Variables

    [Header("Card Bg")]
    [SerializeField] private Image cardBgImageRef;

    [Header("Card Wild Images")]
    [SerializeField] private Image[] cardImages;
    [SerializeField] private Image cardMiddleImage;

    [Header("Card Number Texts")]
    [SerializeField] private TMP_Text[] cardNumberTexts;
    [SerializeField] private TMP_Text cardMiddleText;    
    public Button CardButtonRef;
    public Image CoverImageRef;

    #endregion

    #region Unity Default Methods

    public void InitializeCardData(
    Sprite cardBgImage,
    Color middleImageColor,
    string cornerText,
    Vector2 middleImageSizeDelta,
    string middleText = "",
    Sprite cornerImage = null,
    Sprite middleImageSprite = null
)
    {
        // Set background image
        if (cardBgImage != null)
        {
            this.cardBgImageRef.sprite = cardBgImage;
        }

        // Set middle image
        if (middleImageSprite != null)
        {
            cardMiddleImage.sprite = middleImageSprite;
            cardMiddleImage.rectTransform.sizeDelta = middleImageSizeDelta;
            cardMiddleImage.enabled = true;
        }
        else
        {
            cardMiddleImage.enabled = false;
        }

        cardMiddleImage.color = middleImageColor;

        // Handle corner display: Images have priority over text
        bool useCornerImages = cornerImage != null;

        // Set corner images
        foreach (var img in cardImages)
        {
            if (useCornerImages)
            {
                img.sprite = cornerImage;
                img.color = Color.white;
                img.enabled = true;
            }
            else
            {
                img.enabled = false;
            }
        }

        // Set corner texts
        foreach (var text in cardNumberTexts)
        {
            if (!useCornerImages && !string.IsNullOrEmpty(cornerText))
            {
                text.text = cornerText;
                text.enabled = true;
            }
            else
            {
                text.enabled = false;
            }
        }

        // Set middle text
        cardMiddleText.text = middleText;
        cardMiddleText.color = middleImageColor;
        cardMiddleText.enabled = !string.IsNullOrEmpty(middleText);
    }

    #endregion

}

[System.Serializable]
public class Card
{
    public int Number { get; private set; }
    public string Color { get; private set; }
    public CardType_UNO Type
    {
        get
        {
            // Only 13 and 14 are wild cards
            return Number switch
            {
                10 => CardType_UNO.Skip,
                11 => CardType_UNO.Reverse,
                12 => CardType_UNO.DrawTwo,
                13 => CardType_UNO.Wild_ColorChange,
                14 => CardType_UNO.Wild_DrawFour,
                _ => CardType_UNO.Number
            };
        }
        private set { }
    }
    public bool IsWild => Type == CardType_UNO.Wild_ColorChange || Type == CardType_UNO.Wild_DrawFour;

    public Card(int number, string color, CardType_UNO type)
    {
        Number = number;
        Color = color;
        Type = type;
    }

    public bool IsPlayable()
    {
        Card topCard = GameManager.Instance.GetDeckManager().TopDiscardCard;
        if (topCard == null) return false;

        string currentColor = GameManager.Instance.CurrentColor;

        if (IsWild) return true;

        // Match by color is always allowed
        if (Color == currentColor)
            return true;

        // Match by exact number (only for number cards)
        if (Type == CardType_UNO.Number && topCard.Type == CardType_UNO.Number)
        {
            return Number == topCard.Number;
        }
        // Match by action type (for non-number cards)
        else if (Type != CardType_UNO.Number && Type == topCard.Type)
        {
            return true;
        }

        return false;
    }
}

public enum CardType_UNO
{
    Number,
    Skip,
    Reverse,
    DrawTwo,
    Wild_ColorChange,
    Wild_DrawFour
}