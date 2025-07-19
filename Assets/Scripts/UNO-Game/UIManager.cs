using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class PlayerProfiles
{
    public GameObject PlayerProfileGO;
    public TMP_Text PlayerNamesTexts;
    public TMP_Text PlayerHandTexts;
}

public class UIManager : MonoBehaviour
{

    #region Variables

    [SerializeField] public RectTransform canvasTransform;
    public Toggle[] aiPlayerToggles;

    private float scrollTimer = 0;
    private const float SCROLL_SPEED = 0.5f;
    [SerializeField] float xOffset = -150f;
    [SerializeField] int minAmountOfCard = 6;
    private float cardWidth;
    private float scrollStartX;
    private List<RectTransform> scrollingCards = new List<RectTransform>();

    [SerializeField] private Canvas MainMenuUIRef;
    [SerializeField] private Canvas AISelectionUIRef;
    [SerializeField] private Canvas GameplayUIRef;


    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Transform playerHandContentHolder;

    [SerializeField] private Transform discardPileContainer;
    private GameObject currentDiscardCardView;

    [SerializeField] private GameObject wildColorChooserPanel;
    [SerializeField] private Canvas pausePanel;
    [SerializeField] private Canvas gameOverPanel;
    [SerializeField] private TMP_Text winnerNameText;

    [Header("AI Player UI")]
    public List<PlayerProfiles> PlayerProfiles = new List<PlayerProfiles>();

    private Card pendingWildCard;

    internal bool humanPlayerMadeMove = false;
    public bool HasHumanPlayerMadeMove() => humanPlayerMadeMove;
    public void SetHumanPlayerMadeMove(bool status) => humanPlayerMadeMove = status;

    #endregion

    #region Unity Default Methods

    void Start()
    {
        InitializeMenuCards();
    }

    void Update()
    {
        scrollTimer += Time.deltaTime;
        if (scrollTimer >= SCROLL_SPEED)
        {
            ScrollMenuCards();
            scrollTimer = 0;
        }
    }

    #endregion

    #region Main Menu Methods

    private void InitializeMenuCards()
    {
        // Clear existing cards
        foreach (RectTransform cardObj in scrollingCards)
        {
            Destroy(cardObj.gameObject);
        }
        scrollingCards.Clear();

        // Create and measure a sample card
        List<Card> tempCards = GameManager.Instance.CardDB.CreateFullDeck();
        Shuffle(tempCards);

        if (tempCards.Count == 0) return;

        // Create first card to measure width
        RectTransform sampleCard = GameManager.Instance.GetDeckManager().CreateCardView(
            tempCards[0],
            canvasTransform
        ).GetComponent<RectTransform>();

        cardWidth = sampleCard.rect.width;
        Destroy(sampleCard.gameObject);

        // Calculate starting position (left edge + half card width)
        scrollStartX = -canvasTransform.rect.width / 2 + cardWidth / 2;

        // Create visible cards
        for (int i = 0; i < Mathf.Min(minAmountOfCard, tempCards.Count); i++)
        {
            RectTransform cardView = GameManager.Instance.GetDeckManager().CreateCardView(
                tempCards[i],
                canvasTransform
            ).GetComponent<RectTransform>();

            if (cardView != null)
            {
                // Position card based on canvas width
                cardView.anchoredPosition = new Vector2(
                    scrollStartX + (i * xOffset),
                    0f
                );
                scrollingCards.Add(cardView);
            }
        }
    }

    private void Shuffle<T>(List<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = UnityEngine.Random.Range(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    private void ScrollMenuCards()
    {
        if (scrollingCards.Count == 0) return;

        // Move last card to front for rightward scrolling
        RectTransform lastCard = scrollingCards[scrollingCards.Count - 1];
        scrollingCards.RemoveAt(scrollingCards.Count - 1);
        scrollingCards.Insert(0, lastCard);

        // Reposition all cards
        for (int i = 0; i < scrollingCards.Count; i++)
        {
            scrollingCards[i].anchoredPosition = new Vector2(
                scrollStartX + (i * xOffset),
                0f
            );
        }
    }

    public void OpenAIToggleUI()
    {
        MainMenuUIRef.enabled = false;
        AISelectionUIRef.enabled = true;
    }

    public void OpenMainMenuUI()
    {
        AISelectionUIRef.enabled = false;
        MainMenuUIRef.enabled = true;
    }

    public void StartGameButton()
    {
        int numberOfAI = 0;
        // Use toggle index instead of name parsing
        for (int i = 0; i < aiPlayerToggles.Length; i++)
        {
            if (aiPlayerToggles[i].isOn)
            {
                // +1 because index 0 = 1 AI, index 1 = 2 AI, etc.
                numberOfAI = i + 1;
                break;
            }
        }

        AISelectionUIRef.enabled = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame(numberOfAI);
            GameplayUIRef.enabled = true;
        }
        else
        {
            Debug.LogError("GameManager.Instance is null. Cannot start game.");
            // Optional: Re-enable menu if game can't start
            AISelectionUIRef.enabled = true;
        }
    }

    #endregion

    #region Management Methods

    public void Initialize()
    {
        // Set up initial UI states, hide panels
        dialogueText.text = "Welcome to UNO!";
        wildColorChooserPanel.SetActive(false);
        pausePanel.enabled = false;
        gameOverPanel.enabled = false;
        currentDiscardCardView = null;
        Debug.Log("UIManager Initialized.");
    }

    public void DisplayDialogue(string message)
    {
        dialogueText.text = message;
    }

    public void DisablePlayerHand()
    {
        if (playerHandContentHolder == null) return;
        for (int i = playerHandContentHolder.transform.childCount - 1; i >= 0; i--)
        {
            Card_UI card_UI = playerHandContentHolder.transform.GetChild(i).GetComponent<Card_UI>();
            if (card_UI != null)
            {
                card_UI.CardButtonRef.onClick.RemoveAllListeners();
                card_UI.CoverImageRef.enabled = true;
            }
        }
    }
    
    public void UpdatePlayerCardCount(IPlayer player)
    {
        var profile = PlayerProfiles.Find(p => p.PlayerNamesTexts.text.Equals(player.Name));
        if (profile != null)
        {
            profile.PlayerHandTexts.text = player.CardsLeft.ToString();
        }
        else
        {
            Debug.LogWarning($"Profile not found for: {player.Name}");
        }
    }

    public void UpdatePlayerHandDisplay(IPlayer player, CardType_UNO? penaltyType = null)
    {
        // Clear existing cards from hand display
        for (int i = playerHandContentHolder.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(playerHandContentHolder.transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < player.Hand.Count; i++)
        {
            Card card = player.Hand[i];
            GameObject cardView = GameManager.Instance.GetDeckManager().CreateCardView(card, playerHandContentHolder.transform);
            if (cardView != null)
            {
                Card_UI card_UI = cardView.GetComponent<Card_UI>();
                if (card_UI != null)
                {
                    // Check if card is stackable in current penalty context
                    bool isStackable = penaltyType.HasValue && card.Type == penaltyType.Value;

                    // Card is playable if it meets standard rules OR is stackable
                    bool isPlayable = player.CanPlayCard(card) || isStackable;

                    card_UI.CoverImageRef.enabled = !isPlayable;

                    if (isPlayable)
                    {
                        card_UI.CardButtonRef.onClick.AddListener(() => OnHumanPlayerCardClicked(card));
                    }
                    else
                    {
                        card_UI.CardButtonRef.onClick.RemoveAllListeners();
                    }
                }
            }
        }
    }

    public void UpdateDiscardPileDisplay(Card topCard)
    {
        if (topCard == null) return;

        // Keep a reference to the old card
        GameObject oldCard = currentDiscardCardView;
        currentDiscardCardView = GameManager.Instance.GetDeckManager().CreateCardView(topCard, discardPileContainer);
        if (currentDiscardCardView == null)
        {
            Debug.LogError($"[UIManager] Could not create CardView for {topCard.Color} {topCard.Number} {topCard.Type}");
            return;
        }

        // Animate the new one
        StartCoroutine(PlayDiscardAnimation(currentDiscardCardView));

        // Optionally destroy the old one after some delay
        if (oldCard != null)
        {
            Destroy(oldCard, 0.5f); // Wait for animation to finish
        }
    }

    private IEnumerator PlayDiscardAnimation(GameObject cardView)
    {
        // Example animation - scale from small to normal
        cardView.transform.localScale = Vector3.zero;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            cardView.transform.localScale = Vector3.Lerp(
                Vector3.zero,
                Vector3.one,
                elapsed / duration
            );
            elapsed += Time.deltaTime;
            cardView.transform.localScale = Vector3.one;
            yield return null;
        }
    }

    public void ShowWildColorChooser()
    {
        DisablePlayerHand(); // Disable hand    

        // Enable color buttons
        wildColorChooserPanel.SetActive(true);
    }

    public void OnWildColorChosen(string chosenColor)
    {
        wildColorChooserPanel.SetActive(false);
        if (pendingWildCard != null)
        {            
            var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
            currentPlayer.PlaySelectedCard(pendingWildCard);
            GameManager.Instance.SetWildColor(chosenColor);
            pendingWildCard = null;
        }
    }

    public void ShowPauseMenu(bool show)
    {
        pausePanel.enabled = show;
    }

    public void DisplayGameOver(string winnerName)
    {
        gameOverPanel.enabled = true;
        winnerNameText.text = $"{winnerName} wins!";
    }

    public void OnHumanPlayerCardClicked(Card card)
    {
        var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer == null) return;
        if (card.IsWild)
        {
            pendingWildCard = card;
            ShowWildColorChooser();
        }
        else
        {
            currentPlayer.PlaySelectedCard(card);
            SetHumanPlayerMadeMove(true);
            UpdatePlayerHandDisplay(currentPlayer);
            UpdateDiscardPileDisplay(GameManager.Instance.GetDeckManager().TopDiscardCard);
        }
    }

    public void OnDrawCardButtonClicked()
    {
        var currentPlayer = GameManager.Instance.GetTurnManager().GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer != null)
        {
            currentPlayer.DrawCardAction();
            SetHumanPlayerMadeMove(true);

            // Update UI immediately
            UpdatePlayerHandDisplay(currentPlayer);
        }
    }

    #endregion

}