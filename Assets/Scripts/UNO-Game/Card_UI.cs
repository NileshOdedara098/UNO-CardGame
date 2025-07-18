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
