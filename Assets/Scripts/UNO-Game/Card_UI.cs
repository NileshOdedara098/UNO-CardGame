using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Card_UI : MonoBehaviour
{
    #region Variables

    public Card CardData { get; set; }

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
    Sprite middleImageSprite = null)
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

    public void OnClickPlayCard()
    {
        if (Time.timeScale <= 0f || GameManager.Instance == null) return;
        var uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.IsRulesOpen()) return;

        var turnManager = GameManager.Instance.GetTurnManager();
        if (turnManager == null) return;

        // Get card reference from component instead of parameter
        var currentPlayer = turnManager.GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer == null) return;

        currentPlayer.PlaySelectedCard(CardData);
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