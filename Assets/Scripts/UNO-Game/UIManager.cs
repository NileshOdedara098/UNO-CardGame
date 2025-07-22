using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Color = UnityEngine.Color;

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

    [Header("New UI Elements")]
    [SerializeField] private Button endTurnButton;
    [SerializeField] private Button unoButton;
    [SerializeField] private Image directionIndicator;
    [SerializeField] private Sprite normalDirectionSprite;
    [SerializeField] private Sprite reverseDirectionSprite;
    [SerializeField] internal GameObject cardPrefab;

    [Serializable]
    private class CardPool
    {
        private Queue<GameObject> pool = new Queue<GameObject>();
        private GameObject prefab;

        public CardPool(GameObject cardPrefab, int initialSize)
        {
            prefab = cardPrefab;
            for (int i = 0; i < initialSize; i++)
            {
                GameObject card = Instantiate(prefab);
                card.SetActive(false);
                pool.Enqueue(card);
            }
        }

        public GameObject GetCard(Transform parent)
        {
            if (pool.Count == 0)
                ExpandPool(5);

            GameObject card = pool.Dequeue();
            card.transform.SetParent(parent);
            card.SetActive(true);
            return card;
        }

        public void ReturnCard(GameObject card)
        {
            card.SetActive(false);
            card.transform.SetParent(null);
            pool.Enqueue(card);
        }

        private void ExpandPool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject card = Instantiate(prefab);
                card.SetActive(false);
                pool.Enqueue(card);
            }
        }
    }
    private CardPool cardPool;

    #endregion

    #region Unity Default Methods

    void Start()
    {
        cardPool = new CardPool(cardPrefab, 20);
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
        // Return existing cards to pool
        foreach (RectTransform cardObj in scrollingCards)
        {
            if (cardObj != null) cardPool.ReturnCard(cardObj.gameObject);
        }
        scrollingCards.Clear();

        // Use DeckManager to create and shuffle cards
        List<Card> tempCards = GameManager.Instance.CardDB.CreateFullDeck();
        DeckManager.Shuffle(tempCards); // Use static shuffle method

        if (tempCards.Count == 0) return;

        // Create sample card using pool
        GameObject sampleCardObj = cardPool.GetCard(canvasTransform);
        DeckManager deckManager = GameManager.Instance.GetDeckManager();
        deckManager.ConfigureCardView(sampleCardObj, tempCards[0]);

        // Measure card width
        RectTransform sampleCard = sampleCardObj.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(sampleCard);
        cardWidth = sampleCard.rect.width;
        cardPool.ReturnCard(sampleCardObj); // Return immediately after measurement

        // Calculate positions
        scrollStartX = -canvasTransform.rect.width / 2 + cardWidth / 2;

        // Create visible cards using pool
        for (int i = 0; i < Mathf.Min(minAmountOfCard, tempCards.Count); i++)
        {
            GameObject cardView = cardPool.GetCard(canvasTransform);
            deckManager.ConfigureCardView(cardView, tempCards[i]);
            RectTransform cardRect = cardView.GetComponent<RectTransform>();

            if (cardRect != null)
            {
                cardRect.anchoredPosition = new Vector2(
                    scrollStartX + (i * xOffset),
                    0f
                );
                scrollingCards.Add(cardRect);
            }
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

        // Return existing cards to pool
        foreach (RectTransform cardObj in scrollingCards)
        {
            if (cardObj != null) cardPool.ReturnCard(cardObj.gameObject);
        }
        scrollingCards.Clear();
    }

    public void OpenMainMenuUI()
    {
        AISelectionUIRef.enabled = false;
        MainMenuUIRef.enabled = true;
        InitializeMenuCards(); // Reinitialize when returning to menu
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
        // Setup new UI elements
        endTurnButton.onClick.AddListener(OnEndTurnClicked);
        unoButton.onClick.AddListener(OnUnoClicked);
        endTurnButton.gameObject.SetActive(false);
        unoButton.gameObject.SetActive(false);
        directionIndicator.gameObject.SetActive(false);
        Debug.Log("UIManager Initialized.");
    }

    public void ShowDirectionIndicator(bool reversed)
    {
        directionIndicator.sprite = reversed ? reverseDirectionSprite : normalDirectionSprite;
        directionIndicator.gameObject.SetActive(true);
        StartCoroutine(HideDirectionIndicatorAfterDelay(2f));
    }

    private IEnumerator HideDirectionIndicatorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        directionIndicator.gameObject.SetActive(false);
    }

    public void HighlightStackableCards(CardType_UNO penaltyType)
    {
        if (playerHandContentHolder == null) return;

        for (int i = 0; i < playerHandContentHolder.transform.childCount; i++)
        {
            Transform child = playerHandContentHolder.transform.GetChild(i);
            Card_UI cardUI = child.GetComponent<Card_UI>();
            if (cardUI != null)
            {
                Card card = cardUI.CardData;
                if (card != null && card.Type == penaltyType)
                {
                    // Highlight stackable cards
                    cardUI.GetComponent<Image>().color = Color.yellow;
                    cardUI.CardButtonRef.onClick.RemoveAllListeners();
                    cardUI.CardButtonRef.onClick.AddListener(() =>
                        OnHumanPlayerCardClicked(card)
                    );
                    cardUI.CoverImageRef.enabled = false;
                }
                else
                {
                    cardUI.GetComponent<Image>().color = Color.white;
                    cardUI.CoverImageRef.enabled = true;
                }
            }
        }
    }

    public void EnableEndTurnButton(bool enable)
    {
        endTurnButton.gameObject.SetActive(enable);
    }

    public void SetUnoButtonActive(bool active)
    {
        unoButton.gameObject.SetActive(active);
    }

    private void OnEndTurnClicked()
    {
        SetHumanPlayerMadeMove(true);
        endTurnButton.gameObject.SetActive(false);
    }

    private void OnUnoClicked()
    {
        var player = GameManager.Instance.GetTurnManager().GetCurrentPlayer();
        GameManager.Instance.NotifyUnoCalled(player);
        unoButton.gameObject.SetActive(false);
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
        var playerScript = player as HumanPlayer;
        if (playerScript == null)
            return;

        // Clear existing cards using pool
        for (int i = playerHandContentHolder.transform.childCount - 1; i >= 0; i--)
        {
            GameObject cardObj = playerHandContentHolder.transform.GetChild(i).gameObject;
            cardPool.ReturnCard(cardObj);
        }

        // Add current hand cards
        for (int i = 0; i < playerScript.Hand.Count; i++)
        {
            Card card = playerScript.Hand[i];
            GameObject cardView = cardPool.GetCard(playerHandContentHolder.transform);
            Card_UI cardUI = cardView.GetComponent<Card_UI>();
            if (cardUI != null)
            {
                cardUI.CardData = card;
                GameManager.Instance.GetDeckManager().ConfigureCardView(cardView, card);

                // Check if card is stackable
                bool isStackable = penaltyType.HasValue && card.Type == penaltyType.Value;
                bool isPlayable = playerScript.CanPlayCard(card) || isStackable;
                cardUI.CoverImageRef.enabled = !isPlayable;
                if (isPlayable)
                {
                    cardUI.CardButtonRef.onClick.AddListener(() => OnHumanPlayerCardClicked(card));
                }
                else
                {
                    cardUI.CardButtonRef.onClick.RemoveAllListeners();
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
            GameManager.Instance.ProcessPlayedCard(currentPlayer, pendingWildCard, chosenColor);
            SetHumanPlayerMadeMove(true);
            pendingWildCard = null;
            UpdatePlayerHandDisplay(currentPlayer);
            UpdateDiscardPileDisplay(GameManager.Instance.GetDeckManager().TopDiscardCard);
        }
    }

    public void SetPendingWildCard(Card card)
    {
        pendingWildCard = card;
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
        // Get card reference from component instead of parameter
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