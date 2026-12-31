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

[Serializable]
public class EndScreenStandingCard
{
    public GameObject CardRoot;
    public Image BorderImage;
    public Image BackgroundImage;
    public Image RankBadgeImage;
    public TMP_Text RankText;
    public Image AvatarImage;
    public TMP_Text PlayerNameText;
    public TMP_Text ScoreText;
}

public class UIManager : MonoBehaviour
{

    #region Variables

    public RectTransform canvasTransform;
    public Toggle[] aiPlayerToggles;

    [Header("Main Menu Card Scroller")]
    [SerializeField] private float menuScrollSpeed = 90f;
    [SerializeField] private float menuScrollSpeedMultiplier = 1f;
    [SerializeField] private float menuScrollAcceleration = 360f;
    [SerializeField] private float menuWaveAmplitude = 6f;
    [SerializeField] private float menuWaveFrequency = 1.6f;
    [SerializeField] private float menuMaxTiltDegrees = 2f;
    [SerializeField] float xOffset = -150f;
    [SerializeField] int minAmountOfCard = 6;
    private float menuCardStep = 200f;
    private float menuScrollSpan = 2000f;
    private float lastMenuContainerWidth = -1f;
    private float scrollOffset = 0f;
    private float menuWaveTime = 0f;
    private float currentMenuScrollSpeed = 90f;
    private bool isMenuScrollPaused = false;
    private List<RectTransform> scrollingCards = new List<RectTransform>();

    public float MenuScrollSpeed => currentMenuScrollSpeed;
    public float TargetMenuScrollSpeed => isMenuScrollPaused ? 0f : menuScrollSpeed * menuScrollSpeedMultiplier;
    public float MenuScrollSpeedMultiplier => menuScrollSpeedMultiplier;
    public bool IsMenuScrollPaused => isMenuScrollPaused;

    [SerializeField] private Canvas MainMenuUIRef;
    [SerializeField] private Canvas AISelectionUIRef;
    [SerializeField] private Canvas GameplayUIRef;


    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Transform playerHandContentHolder;

    [SerializeField] private Transform discardPileContainer;
    private GameObject currentDiscardCardView;
    private GameObject fadingDiscardCardView;

    [SerializeField] private GameObject wildColorChooserPanel;
    [SerializeField] private Canvas pausePanel;
    [SerializeField] private Canvas gameOverPanel;
    [SerializeField] private TMP_Text winnerNameText;

    [Header("Player Roster UI")]
    public List<PlayerProfiles> PlayerProfiles = new List<PlayerProfiles>();

    private Card pendingWildCard;

    private bool humanPlayerMadeMove = false;
    public bool HasHumanPlayerMadeMove() => humanPlayerMadeMove;
    public void SetHumanPlayerMadeMove(bool status) => humanPlayerMadeMove = status;

    [Header("Gameplay Controls")]
    [SerializeField] private Button endTurnButton;
    [SerializeField] private Button unoButton;
    [SerializeField] private Image directionIndicator;
    [SerializeField] private Sprite normalDirectionSprite;
    [SerializeField] private Sprite reverseDirectionSprite;
    [SerializeField] internal GameObject cardPrefab;

    [Header("Additional Gameplay UI")]
    [SerializeField] private Button drawDeckButton;
    [SerializeField] private Image activeColorIndicator;
    [SerializeField] private GameObject penaltyChoicePanel;
    [SerializeField] private Button acceptPenaltyButton;
    [SerializeField] private Button challengeWildFourButton;
    [SerializeField] private Button stackPenaltyButton;
    [SerializeField] private TMP_Text penaltyPromptText;

    [Header("Sprint 3 Setup & Gameplay UI")]
    [SerializeField] private TMP_Text stackingRuleButtonText;
    [SerializeField] private TMP_Text matchModeButtonText;
    [SerializeField] private TMP_Text aiDifficultyButtonText;
    [SerializeField] private Button sortHandButton;
    [SerializeField] private TMP_Text scoreboardText;
    [SerializeField] private TMP_Text playAgainButtonText;

    [Header("Sprint 4 Polish & Rules UI")]
    [SerializeField] private GameObject rulesPanel;
    [SerializeField] private TMP_Text muteButtonText;

    [Header("Settings Modal (UNO-005)")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumePercentText;

    private const float VolumePreviewDebounceSeconds = 0.08f;
    private float lastVolumePreviewTime = -1f;

    [Header("Concept 3 End Screen Standings")]
    [SerializeField] private GridLayoutGroup endScreenStandingsGrid;
    [SerializeField] private List<EndScreenStandingCard> endScreenStandingCards = new List<EndScreenStandingCard>();
    [SerializeField] private Sprite crownAvatarSprite;
    [SerializeField] private Sprite humanAvatarSprite;
    [SerializeField] private Sprite botAvatarSprite;

    private static readonly Color ActiveTurnNameColor = new Color(1f, 0.85f, 0.25f, 1f);
    private static readonly Color UnoBadgeGoldColor = new Color(1f, 209f / 255f, 102f / 255f, 1f);
    private static readonly Color EndGoldColor = Colors.FromHex("FACC15");
    private static readonly Color EndGoldFillColor = Colors.FromHex("2D2618");
    private static readonly Color EndSteelBorderColor = Colors.FromHex("3B4F73");
    private static readonly Color EndNavyFillColor = Colors.FromHex("162238");
    private static readonly Color EndSlateBadgeColor = Colors.FromHex("24324D");
    private static readonly Color EndDarkInkColor = Colors.FromHex("0F172A");
    private static readonly Color EndLightSlateColor = Colors.FromHex("CBD5E1");
    private static readonly Color EndIceSlateColor = Colors.FromHex("E2E8F0");

    private PenaltyStackingRule selectedStackingRule = PenaltyStackingRule.Matching;
    private MatchMode selectedMatchMode = MatchMode.QuickMatch;
    private AiDifficulty selectedAiDifficulty = AiDifficulty.Standard;

    public PenaltyStackingRule SelectedStackingRule => selectedStackingRule;
    public MatchMode SelectedMatchMode => selectedMatchMode;
    public AiDifficulty SelectedAiDifficulty => selectedAiDifficulty;

    private Coroutine directionIndicatorCoroutine;
    private Coroutine discardAnimationCoroutine;
    private Coroutine colorPulseCoroutine;
    private string lastActiveColor = string.Empty;

    private class CardPool
    {
        private Queue<GameObject> pool = new Queue<GameObject>();
        private GameObject prefab;
        private Vector2 templateAnchorMin = new Vector2(0.5f, 0.5f);
        private Vector2 templateAnchorMax = new Vector2(0.5f, 0.5f);
        private Vector2 templatePivot = new Vector2(0.5f, 0.5f);
        private Vector2 templateSizeDelta = new Vector2(200f, 300f);

        public CardPool(GameObject cardPrefab, int initialSize)
        {
            prefab = cardPrefab;
            if (prefab == null) return;
            RectTransform rt = prefab.GetComponent<RectTransform>();
            if (rt != null)
            {
                templateAnchorMin = rt.anchorMin;
                templateAnchorMax = rt.anchorMax;
                templatePivot = rt.pivot;
                templateSizeDelta = rt.sizeDelta;
            }
            for (int i = 0; i < initialSize; i++)
            {
                GameObject card = Instantiate(prefab);
                card.SetActive(false);
                pool.Enqueue(card);
            }
        }

        public GameObject GetCard(Transform parent)
        {
            if (prefab == null) return null;
            if (pool.Count == 0)
                ExpandPool(5);

            GameObject card = pool.Dequeue();
            card.transform.SetParent(parent, false);
            ResetCardState(card);
            card.SetActive(true);
            return card;
        }

        public void ReturnCard(GameObject card)
        {
            if (card == null) return;
            ResetCardState(card);
            card.SetActive(false);
            card.transform.SetParent(null, false);
            pool.Enqueue(card);
        }

        private void ResetCardState(GameObject card)
        {
            RectTransform rt = card.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = templateAnchorMin;
                rt.anchorMax = templateAnchorMax;
                rt.pivot = templatePivot;
                rt.sizeDelta = templateSizeDelta;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }

            Card_UI cardUI = card.GetComponent<Card_UI>();
            if (cardUI != null)
            {
                cardUI.CardData = null;
                if (cardUI.CoverImageRef != null) cardUI.CoverImageRef.enabled = false;
                if (cardUI.CardButtonRef != null)
                {
                    cardUI.CardButtonRef.onClick.RemoveAllListeners();
                    cardUI.CardButtonRef.enabled = true;
                    cardUI.CardButtonRef.interactable = true;
                }
            }
        }

        private void ExpandPool(int count)
        {
            if (prefab == null) return;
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
        if (cardPrefab != null)
        {
            cardPool = new CardPool(cardPrefab, 20);
        }
        UpdateSetupOptionLabels();
        RefreshAudioSettingsUI();
        InitializeMenuCards();
    }

    void Update()
    {
        if (MainMenuUIRef != null && !MainMenuUIRef.enabled) return;

        if (canvasTransform != null && lastMenuContainerWidth > 0f &&
            Mathf.Abs(canvasTransform.rect.width - lastMenuContainerWidth) > 1f)
        {
            InitializeMenuCards();
        }

        StepMenuScroll(Time.deltaTime);
    }

    #endregion

    #region Main Menu Methods

    private void InitializeMenuCards()
    {
        if (cardPool == null || canvasTransform == null || GameManager.Instance == null || GameManager.Instance.CardDB == null)
            return;

        // Return existing cards to pool
        foreach (RectTransform cardObj in scrollingCards)
        {
            if (cardObj != null) cardPool.ReturnCard(cardObj.gameObject);
        }
        scrollingCards.Clear();

        List<Card> tempCards = GameManager.Instance.CardDB.CreateFullDeck();
        DeckManager.Shuffle(tempCards);

        if (tempCards.Count == 0) return;

        // Create sample card using pool
        GameObject sampleCardObj = cardPool.GetCard(canvasTransform);
        DeckManager deckManager = GameManager.Instance.GetDeckManager();
        if (sampleCardObj == null || deckManager == null)
        {
            if (sampleCardObj != null) cardPool.ReturnCard(sampleCardObj);
            return;
        }

        deckManager.ConfigureCardView(sampleCardObj, tempCards[0]);

        // Measure card width
        RectTransform sampleCard = sampleCardObj.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(sampleCard);
        float measuredCardWidth = sampleCard.rect.width > 1f ? sampleCard.rect.width : 200f;
        cardPool.ReturnCard(sampleCardObj);

        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasTransform);
        float containerWidth = canvasTransform.rect.width > 1f ? canvasTransform.rect.width : 1920f;
        lastMenuContainerWidth = containerWidth;

        menuCardStep = Mathf.Max(20f, Mathf.Abs(xOffset) > 1f ? Mathf.Abs(xOffset) : measuredCardWidth);
        int targetCount = Mathf.Max(minAmountOfCard, Mathf.CeilToInt(containerWidth / menuCardStep) + 2);
        int spawnCount = Mathf.Min(targetCount, tempCards.Count);
        menuScrollSpan = Mathf.Max(menuCardStep, spawnCount * menuCardStep);
        scrollOffset = 0f;
        menuWaveTime = 0f;
        currentMenuScrollSpeed = TargetMenuScrollSpeed;

        // Keep decorative scroller behind menu Logo/Play/Exit buttons
        if (MainMenuUIRef != null && canvasTransform.parent == MainMenuUIRef.transform && MainMenuUIRef.transform.childCount > 1)
        {
            canvasTransform.SetSiblingIndex(1);
        }

        // Create visible cards using pool
        for (int i = 0; i < spawnCount; i++)
        {
            GameObject cardView = cardPool.GetCard(canvasTransform);
            if (cardView == null) continue;
            deckManager.ConfigureCardView(cardView, tempCards[i]);

            Card_UI cardUI = cardView.GetComponent<Card_UI>();
            if (cardUI != null)
            {
                if (cardUI.CoverImageRef != null) cardUI.CoverImageRef.enabled = false;
                if (cardUI.CardButtonRef != null)
                {
                    cardUI.CardButtonRef.onClick.RemoveAllListeners();
                    cardUI.CardButtonRef.enabled = false;
                }
            }

            RectTransform cardRect = cardView.GetComponent<RectTransform>();

            if (cardRect != null)
            {
                scrollingCards.Add(cardRect);
            }
        }

        menuScrollSpan = Mathf.Max(menuCardStep, scrollingCards.Count * menuCardStep);
        ApplyMenuCardTransforms();
    }

    /// <summary>
    /// Sets the base horizontal scroll speed (in UI units/sec). Negative values reverse scroll direction.
    /// </summary>
    public void SetMenuScrollSpeed(float speed, bool immediate = false)
    {
        menuScrollSpeed = speed;
        if (immediate || menuScrollAcceleration <= 0f)
        {
            currentMenuScrollSpeed = TargetMenuScrollSpeed;
        }
    }

    /// <summary>
    /// Sets a dynamic multiplier on top of the base menu scroll speed (e.g. slow-down, boost, or reverse).
    /// </summary>
    public void SetMenuScrollSpeedMultiplier(float multiplier, bool immediate = false)
    {
        menuScrollSpeedMultiplier = multiplier;
        if (immediate || menuScrollAcceleration <= 0f)
        {
            currentMenuScrollSpeed = TargetMenuScrollSpeed;
        }
    }

    /// <summary>
    /// Configures subtle vertical wave motion and tilt on the home menu card strip.
    /// </summary>
    public void SetMenuScrollWave(float amplitude, float frequency, float maxTiltDegrees)
    {
        menuWaveAmplitude = Mathf.Max(0f, amplitude);
        menuWaveFrequency = Mathf.Max(0f, frequency);
        menuMaxTiltDegrees = Mathf.Max(0f, maxTiltDegrees);
        ApplyMenuCardTransforms();
    }

    /// <summary>
    /// Pauses or resumes smooth menu card scrolling (optionally snapping velocity immediately).
    /// </summary>
    public void PauseMenuScroll(bool paused, bool immediate = false)
    {
        isMenuScrollPaused = paused;
        if (immediate || menuScrollAcceleration <= 0f)
        {
            currentMenuScrollSpeed = TargetMenuScrollSpeed;
        }
    }

    /// <summary>
    /// Advances the continuous marquee scroll and subtle wave animation by deltaTime seconds.
    /// </summary>
    public void StepMenuScroll(float deltaTime)
    {
        if (deltaTime <= 0f || scrollingCards.Count == 0) return;

        float targetSpeed = TargetMenuScrollSpeed;
        currentMenuScrollSpeed = menuScrollAcceleration > 0f
            ? Mathf.MoveTowards(currentMenuScrollSpeed, targetSpeed, menuScrollAcceleration * deltaTime)
            : targetSpeed;

        if (menuScrollSpan <= 0f)
        {
            menuCardStep = Mathf.Max(20f, Mathf.Abs(xOffset) > 1f ? Mathf.Abs(xOffset) : 200f);
            menuScrollSpan = scrollingCards.Count * menuCardStep;
        }

        scrollOffset = Mathf.Repeat(scrollOffset + currentMenuScrollSpeed * deltaTime, menuScrollSpan);
        menuWaveTime += deltaTime * menuWaveFrequency;

        ApplyMenuCardTransforms();
    }

    private void ApplyMenuCardTransforms()
    {
        int count = scrollingCards.Count;
        if (count == 0) return;

        float halfSpan = menuScrollSpan * 0.5f;
        for (int i = 0; i < count; i++)
        {
            RectTransform card = scrollingCards[i];
            if (card == null) continue;

            float wrappedX = Mathf.Repeat((i * menuCardStep) + scrollOffset + halfSpan, menuScrollSpan) - halfSpan;
            float phase = menuWaveTime + (i * 0.55f);
            float waveY = menuWaveAmplitude > 0f ? (1f + Mathf.Sin(phase)) * menuWaveAmplitude : 0f;
            float tiltZ = menuMaxTiltDegrees > 0f ? Mathf.Cos(phase) * menuMaxTiltDegrees : 0f;

            card.anchoredPosition = new Vector2(wrappedX, waveY);
            card.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
        }
    }

    public void OpenAIToggleUI()
    {
        PlayUiClick();
        CloseOverlayModals();
        if (MainMenuUIRef != null) MainMenuUIRef.enabled = false;
        if (AISelectionUIRef != null) AISelectionUIRef.enabled = true;
        UpdateSetupOptionLabels();

        foreach (RectTransform cardObj in scrollingCards)
        {
            if (cardObj != null && cardPool != null) cardPool.ReturnCard(cardObj.gameObject);
        }
        scrollingCards.Clear();
    }

    public void OnCycleStackingRuleClicked()
    {
        PlayUiClick();
        selectedStackingRule = (PenaltyStackingRule)(((int)selectedStackingRule + 1) % 3);
        UpdateSetupOptionLabels();
    }

    public void OnCycleMatchModeClicked()
    {
        PlayUiClick();
        selectedMatchMode = selectedMatchMode == MatchMode.QuickMatch
            ? MatchMode.Points500
            : MatchMode.QuickMatch;
        UpdateSetupOptionLabels();
    }

    public void OnCycleAiDifficultyClicked()
    {
        PlayUiClick();
        selectedAiDifficulty = (AiDifficulty)(((int)selectedAiDifficulty + 1) % 3);
        UpdateSetupOptionLabels();
    }

    private void UpdateSetupOptionLabels()
    {
        if (stackingRuleButtonText != null)
        {
            stackingRuleButtonText.text = $"Stacking: {selectedStackingRule}";
        }

        if (matchModeButtonText != null)
        {
            string modeLabel = selectedMatchMode == MatchMode.Points500 ? "500 Points" : "Quick Match";
            matchModeButtonText.text = $"Mode: {modeLabel}";
        }

        if (aiDifficultyButtonText != null)
        {
            aiDifficultyButtonText.text = $"AI: {selectedAiDifficulty}";
        }
    }

    public void OpenMainMenuUI()
    {
        PlayUiClick();
        if (AISelectionUIRef != null) AISelectionUIRef.enabled = false;
        if (MainMenuUIRef != null) MainMenuUIRef.enabled = true;
        Canvas.ForceUpdateCanvases();
        InitializeMenuCards();
    }

    public void StartGameButton()
    {
        PlayUiClick();
        int numberOfAI = 1;
        if (aiPlayerToggles != null)
        {
            for (int i = 0; i < aiPlayerToggles.Length; i++)
            {
                if (aiPlayerToggles[i] != null && aiPlayerToggles[i].isOn)
                {
                    numberOfAI = i + 1;
                    break;
                }
            }
        }

        if (AISelectionUIRef != null) AISelectionUIRef.enabled = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame(numberOfAI, selectedStackingRule, selectedMatchMode, selectedAiDifficulty);
            if (GameplayUIRef != null) GameplayUIRef.enabled = true;
        }
        else
        {
            Debug.LogError("GameManager.Instance is null. Cannot start game.");
            if (AISelectionUIRef != null) AISelectionUIRef.enabled = true;
        }
    }

    #endregion

    #region Management Methods

    public void Initialize()
    {
        if (cardPool == null && cardPrefab != null)
        {
            cardPool = new CardPool(cardPrefab, 20);
        }

        ResetGameplayUI();

        if (dialogueText != null) dialogueText.text = "Welcome to UNO!";

        if (unoButton != null)
        {
            BindRuntimeClickIfNeeded(unoButton, OnUnoClicked);
            unoButton.gameObject.SetActive(false);
        }

        if (endTurnButton != null)
        {
            BindRuntimeClickIfNeeded(endTurnButton, OnEndTurnClicked);
            endTurnButton.gameObject.SetActive(false);
        }

        if (sfxVolumeSlider != null)
        {
            BindRuntimeSliderIfNeeded(sfxVolumeSlider, OnSfxVolumeSliderChanged);
        }

        EnsurePenaltyChoiceUI();
        HidePenaltyChoicePanel();
        RefreshAudioSettingsUI();

        Debug.Log("UIManager Initialized.");
    }

    public void ResetGameplayUI()
    {
        if (directionIndicatorCoroutine != null)
        {
            StopCoroutine(directionIndicatorCoroutine);
            directionIndicatorCoroutine = null;
        }
        if (discardAnimationCoroutine != null)
        {
            StopCoroutine(discardAnimationCoroutine);
            discardAnimationCoroutine = null;
        }
        if (colorPulseCoroutine != null)
        {
            StopCoroutine(colorPulseCoroutine);
            colorPulseCoroutine = null;
        }

        pendingWildCard = null;
        humanPlayerMadeMove = false;
        lastActiveColor = string.Empty;

        ClearPlayerHandObjects();
        ClearDiscardPileObjects();

        if (wildColorChooserPanel != null) wildColorChooserPanel.SetActive(false);
        if (rulesPanel != null) rulesPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.enabled = false;
        if (gameOverPanel != null) gameOverPanel.enabled = false;
        if (unoButton != null) unoButton.gameObject.SetActive(false);
        if (endTurnButton != null) endTurnButton.gameObject.SetActive(false);
        if (directionIndicator != null) directionIndicator.gameObject.SetActive(false);
        if (drawDeckButton != null) drawDeckButton.interactable = false;
        if (sortHandButton != null) sortHandButton.interactable = true;
        if (scoreboardText != null) scoreboardText.text = string.Empty;
        if (playAgainButtonText != null) playAgainButtonText.text = "Play Again!";
        if (activeColorIndicator != null) activeColorIndicator.transform.localScale = Vector3.one;
        SetActivePlayerHighlight(null);
        if (PlayerProfiles != null)
        {
            foreach (var profile in PlayerProfiles)
            {
                if (profile != null && profile.PlayerHandTexts != null)
                {
                    profile.PlayerHandTexts.color = Color.white;
                }
            }
        }
        HidePenaltyChoicePanel();
        UpdateActiveColorIndicator(string.Empty);
    }

    private void ClearPlayerHandObjects()
    {
        if (playerHandContentHolder == null) return;
        for (int i = playerHandContentHolder.childCount - 1; i >= 0; i--)
        {
            GameObject cardObj = playerHandContentHolder.GetChild(i).gameObject;
            if (cardPool != null) cardPool.ReturnCard(cardObj);
            else Destroy(cardObj);
        }
    }

    private void ClearDiscardPileObjects()
    {
        ReleaseCardView(fadingDiscardCardView);
        fadingDiscardCardView = null;
        ReleaseCardView(currentDiscardCardView);
        currentDiscardCardView = null;
        if (discardPileContainer == null) return;
        for (int i = discardPileContainer.childCount - 1; i >= 0; i--)
        {
            ReleaseCardView(discardPileContainer.GetChild(i).gameObject);
        }
    }

    private void ReleaseCardView(GameObject cardObj)
    {
        if (cardObj == null) return;
        if (cardPool != null) cardPool.ReturnCard(cardObj);
        else Destroy(cardObj);
    }

    public void SetActivePlayerHighlight(IPlayer activePlayer)
    {
        if (PlayerProfiles == null) return;
        string activeName = activePlayer != null ? activePlayer.Name : null;

        foreach (var profile in PlayerProfiles)
        {
            if (profile == null) continue;
            bool isActive = !string.IsNullOrEmpty(activeName) &&
                            profile.PlayerNamesTexts != null &&
                            string.Equals(profile.PlayerNamesTexts.text, activeName, StringComparison.Ordinal);

            if (profile.PlayerProfileGO != null)
            {
                profile.PlayerProfileGO.transform.localScale = isActive ? Vector3.one * 1.08f : Vector3.one;
            }
            if (profile.PlayerNamesTexts != null)
            {
                profile.PlayerNamesTexts.color = isActive ? ActiveTurnNameColor : Color.white;
            }
        }
    }

    public void UpdatePlayerCardCount(IPlayer player)
    {
        bool hasUno = GameManager.Instance != null && GameManager.Instance.HasCalledUno(player);
        UpdatePlayerCardCount(player, hasUno);
    }

    public void UpdatePlayerCardCount(IPlayer player, bool unoCalled)
    {
        if (player == null || PlayerProfiles == null) return;

        PlayerProfiles profile = null;
        for (int i = 0; i < PlayerProfiles.Count; i++)
        {
            var candidate = PlayerProfiles[i];
            if (candidate != null &&
                candidate.PlayerNamesTexts != null &&
                string.Equals(candidate.PlayerNamesTexts.text, player.Name, StringComparison.Ordinal))
            {
                profile = candidate;
                break;
            }
        }

        if (profile != null && profile.PlayerHandTexts != null)
        {
            bool showUnoBadge = player.CardsLeft == 1 && unoCalled;
            profile.PlayerHandTexts.text = showUnoBadge ? "1  UNO!" : player.CardsLeft.ToString();
            profile.PlayerHandTexts.color = showUnoBadge ? UnoBadgeGoldColor : Color.white;
        }
        else
        {
            Debug.LogWarning($"Profile not found for: {player.Name}");
        }
    }

    public void UpdatePlayerHandDisplay(IPlayer player, CardType_UNO? penaltyType = null, Card forcedPlayableCard = null)
    {
        var playerScript = player as HumanPlayer;
        if (playerScript == null || playerHandContentHolder == null || cardPool == null)
            return;

        ClearPlayerHandObjects();

        var deckManager = GameManager.Instance != null ? GameManager.Instance.GetDeckManager() : null;

        for (int i = 0; i < playerScript.Hand.Count; i++)
        {
            Card card = playerScript.Hand[i];
            GameObject cardView = cardPool.GetCard(playerHandContentHolder);
            if (cardView == null) continue;

            Card_UI cardUI = cardView.GetComponent<Card_UI>();
            if (cardUI != null)
            {
                cardUI.CardData = card;
                if (deckManager != null) deckManager.ConfigureCardView(cardView, card);

                bool isPlayable;
                if (penaltyType.HasValue)
                {
                    PenaltyStackingRule stackingRule = GameManager.Instance != null
                        ? GameManager.Instance.ActiveStackingRule
                        : PenaltyStackingRule.Matching;
                    isPlayable = RuleEngine.CanStackPenalty(card, penaltyType.Value, stackingRule);
                }
                else if (forcedPlayableCard != null)
                {
                    isPlayable = ReferenceEquals(card, forcedPlayableCard);
                }
                else
                {
                    isPlayable = playerScript.CanPlayCard(card);
                }

                if (cardUI.CoverImageRef != null) cardUI.CoverImageRef.enabled = !isPlayable;
                if (cardUI.CardButtonRef != null)
                {
                    cardUI.CardButtonRef.interactable = isPlayable;
                    cardUI.CardButtonRef.onClick.RemoveAllListeners();
                    if (isPlayable)
                    {
                        cardUI.CardButtonRef.onClick.AddListener(() =>
                        {
                            if (IsBlockingModalOpen()) return;
                            if (cardUI.CardButtonRef.interactable)
                            {
                                cardUI.CardButtonRef.interactable = false;
                                cardUI.OnClickPlayCard();
                            }
                        });
                    }
                }
            }
        }
    }

    public void UpdateDiscardPileDisplay(Card topCard)
    {
        if (topCard == null || discardPileContainer == null || GameManager.Instance == null) return;

        var deckManager = GameManager.Instance.GetDeckManager();
        if (deckManager == null) return;

        if (discardAnimationCoroutine != null)
        {
            StopCoroutine(discardAnimationCoroutine);
            discardAnimationCoroutine = null;
        }
        ReleaseCardView(fadingDiscardCardView);
        fadingDiscardCardView = currentDiscardCardView;

        if (cardPool != null)
        {
            currentDiscardCardView = cardPool.GetCard(discardPileContainer);
            if (currentDiscardCardView != null)
            {
                deckManager.ConfigureCardView(currentDiscardCardView, topCard);
                var cardUI = currentDiscardCardView.GetComponent<Card_UI>();
                if (cardUI != null)
                {
                    if (cardUI.CoverImageRef != null) cardUI.CoverImageRef.enabled = false;
                    if (cardUI.CardButtonRef != null) cardUI.CardButtonRef.enabled = false;
                }
            }
        }
        else
        {
            currentDiscardCardView = deckManager.CreateCardView(topCard, discardPileContainer);
        }

        if (currentDiscardCardView == null)
        {
            Debug.LogError($"[UIManager] Could not create CardView for {topCard.Color} {topCard.Number} {topCard.Type}");
            ReleaseCardView(fadingDiscardCardView);
            fadingDiscardCardView = null;
            return;
        }

        if (gameObject.activeInHierarchy)
        {
            discardAnimationCoroutine = StartCoroutine(PlayDiscardAnimation(currentDiscardCardView, fadingDiscardCardView));
        }
        else
        {
            currentDiscardCardView.transform.localScale = Vector3.one;
            ReleaseCardView(fadingDiscardCardView);
            fadingDiscardCardView = null;
        }
    }

    private IEnumerator PlayDiscardAnimation(GameObject cardView, GameObject previousCardView)
    {
        if (cardView == null)
        {
            ReleaseCardView(previousCardView);
            if (ReferenceEquals(fadingDiscardCardView, previousCardView)) fadingDiscardCardView = null;
            yield break;
        }

        cardView.transform.localScale = Vector3.zero;
        const float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (cardView == null) break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Smooth ease-out-back overshoot: 0 -> 1.08 -> 1.0
            const float c1 = 1.5f;
            const float c3 = c1 + 1f;
            float inv = t - 1f;
            float scale = 1f + c3 * inv * inv * inv + c1 * inv * inv;
            cardView.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        if (cardView != null)
        {
            cardView.transform.localScale = Vector3.one;
        }

        ReleaseCardView(previousCardView);
        if (ReferenceEquals(fadingDiscardCardView, previousCardView))
        {
            fadingDiscardCardView = null;
        }
        discardAnimationCoroutine = null;
    }

    public bool IsWildColorChooserOpen()
    {
        return wildColorChooserPanel != null && wildColorChooserPanel.activeSelf;
    }

    public void ShowWildColorChooser(Card card)
    {
        DisablePlayerHand();
        SetEndTurnButtonActive(false);
        SetDrawDeckButtonInteractable(false);
        HidePenaltyChoicePanel();
        pendingWildCard = card;
        if (wildColorChooserPanel != null)
        {
            wildColorChooserPanel.transform.SetAsLastSibling();
            wildColorChooserPanel.SetActive(true);
        }
    }

    public void OnWildColorChosen(string chosenColor)
    {
        if (Time.timeScale <= 0f || IsBlockingModalOpen() || GameManager.Instance == null || pendingWildCard == null) return;
        if (wildColorChooserPanel != null) wildColorChooserPanel.SetActive(false);

        var turnManager = GameManager.Instance.GetTurnManager();
        var currentPlayer = turnManager != null ? turnManager.GetCurrentPlayer() as HumanPlayer : null;
        if (currentPlayer == null) return;

        Card wildToPlay = pendingWildCard;
        pendingWildCard = null;

        if (currentPlayer.PlayCard(wildToPlay))
        {
            currentPlayer.ClearDrawnCardState();
            SetEndTurnButtonActive(false);
            HidePenaltyChoicePanel();
            GameManager.Instance.ProcessPlayedCard(currentPlayer, wildToPlay, chosenColor);
            SetDrawDeckButtonInteractable(false);
            DisablePlayerHand();
            SetHumanPlayerMadeMove(true);
        }
    }

    public void OnDrawCardButtonClicked()
    {
        if (GameManager.Instance == null || !GameManager.Instance.CanHumanDrawCard()) return;

        var currentPlayer = GameManager.Instance.GetTurnManager()?.GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer != null)
        {
            currentPlayer.DrawCardAction();
        }
    }

    public void OnEndTurnClicked()
    {
        if (Time.timeScale <= 0f || GameManager.Instance == null || HasHumanPlayerMadeMove() || IsBlockingModalOpen()) return;

        var currentPlayer = GameManager.Instance.GetTurnManager()?.GetCurrentPlayer() as HumanPlayer;
        if (currentPlayer == null || !currentPlayer.HasDrawnThisTurn) return;

        PlayUiClick();
        currentPlayer.ClearDrawnCardState();
        SetEndTurnButtonActive(false);
        SetUnoButtonActive(false);
        DisablePlayerHand();
        DisplayDialogue($"{currentPlayer.Name} ended their turn.");
        SetHumanPlayerMadeMove(true);
    }

    public void OnAcceptPenaltyClicked()
    {
        if (Time.timeScale <= 0f || IsBlockingModalOpen() || GameManager.Instance == null || !GameManager.Instance.IsPenaltyChoiceOpen) return;
        PlayUiClick();
        HidePenaltyChoicePanel();
        DisablePlayerHand();
        GameManager.Instance.OnHumanAcceptPenalty();
    }

    public void OnChallengeWildFourClicked()
    {
        if (Time.timeScale <= 0f || IsBlockingModalOpen() || GameManager.Instance == null || !GameManager.Instance.IsPenaltyChoiceOpen) return;
        PlayUiClick();
        HidePenaltyChoicePanel();
        DisablePlayerHand();
        GameManager.Instance.OnHumanChallengeWildFour();
    }

    public void OnStackPenaltyClicked()
    {
        if (Time.timeScale <= 0f || IsBlockingModalOpen() || GameManager.Instance == null || !GameManager.Instance.IsPenaltyChoiceOpen) return;
        PlayUiClick();
        HidePenaltyChoicePanel();
        DisplayDialogue("Select a highlighted card in your hand to stack!");
    }

    public void OnPauseButtonClicked(bool pause)
    {
        PlayUiClick();
        Time.timeScale = pause ? 0f : 1f;
        if (pausePanel != null) pausePanel.enabled = pause;
    }

    public void OnPlayAgainClicked()
    {
        PlayUiClick();
        Time.timeScale = 1f;
        CloseOverlayModals();
        if (pausePanel != null) pausePanel.enabled = false;
        if (gameOverPanel != null) gameOverPanel.enabled = false;
        if (GameplayUIRef != null) GameplayUIRef.enabled = true;
        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.IsWaitingForNextRound)
            {
                GameManager.Instance.StartNextRound();
            }
            else
            {
                GameManager.Instance.RestartGame();
            }
        }
    }

    public void OnSortHandClicked()
    {
        if (Time.timeScale <= 0f || GameManager.Instance == null || !GameManager.Instance.IsMatchActive) return;
        if (IsWildColorChooserOpen() || GameManager.Instance.IsPenaltyChoiceOpen || IsBlockingModalOpen()) return;
        if (penaltyChoicePanel != null && penaltyChoicePanel.activeSelf) return;

        var playerManager = GameManager.Instance.GetPlayerManager();
        var turnManager = GameManager.Instance.GetTurnManager();
        if (playerManager == null || turnManager == null) return;

        HumanPlayer human = null;
        foreach (var player in playerManager.Players)
        {
            if (player is HumanPlayer hp)
            {
                human = hp;
                break;
            }
        }
        if (human == null) return;

        PlayUiClick();
        human.SortHand();
        GameManager.Instance.RefreshHumanHandDisplay(human);
    }

    public void OnReturnHomeClicked()
    {
        PlayUiClick();
        Time.timeScale = 1f;
        CloseOverlayModals();
        if (GameManager.Instance != null) GameManager.Instance.StopGame();
        if (pausePanel != null) pausePanel.enabled = false;
        if (gameOverPanel != null) gameOverPanel.enabled = false;
        if (GameplayUIRef != null) GameplayUIRef.enabled = false;
        if (AISelectionUIRef != null) AISelectionUIRef.enabled = false;
        if (MainMenuUIRef != null) MainMenuUIRef.enabled = true;
        Canvas.ForceUpdateCanvases();
        InitializeMenuCards();
    }

    public bool IsRulesOpen()
    {
        return rulesPanel != null && rulesPanel.activeSelf;
    }

    public bool IsSettingsOpen()
    {
        return settingsPanel != null && settingsPanel.activeSelf;
    }

    public bool IsBlockingModalOpen()
    {
        return IsRulesOpen() || IsSettingsOpen();
    }

    public void OnOpenSettingsClicked()
    {
        PlayUiClick();
        RefreshAudioSettingsUI();
        if (settingsPanel != null)
        {
            settingsPanel.transform.SetAsLastSibling();
            settingsPanel.SetActive(true);
        }
    }

    private void CloseOverlayModals()
    {
        bool flushVolume = IsSettingsOpen();
        if (rulesPanel != null) rulesPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (flushVolume) PlayerPrefs.Save();
    }

    public void OnCloseSettingsClicked()
    {
        PlayUiClick();
        if (settingsPanel != null) settingsPanel.SetActive(false);
        PlayerPrefs.Save();
    }

    public void OnSfxVolumeSliderChanged(float value)
    {
        var audio = GetAudioManager();
        float clamped;
        if (audio != null)
        {
            audio.SetSfxVolume(value, saveImmediately: false);
            clamped = audio.SfxVolume;
            if (!audio.IsMuted && Time.unscaledTime - lastVolumePreviewTime >= VolumePreviewDebounceSeconds)
            {
                lastVolumePreviewTime = Time.unscaledTime;
                audio.PlayButtonClick();
            }
        }
        else
        {
            clamped = AudioManager.ClampVolume(value);
            PlayerPrefs.SetFloat(AudioManager.SfxVolumePrefKey, clamped);
        }
        UpdateSfxVolumeLabel(clamped);
    }

    public void RefreshAudioSettingsUI()
    {
        var audio = GetAudioManager();
        float volume = audio != null ? audio.SfxVolume : AudioManager.GetSavedSfxVolume();
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.SetValueWithoutNotify(volume);
        }
        UpdateSfxVolumeLabel(volume);
        RefreshMuteLabel();
    }

    private void UpdateSfxVolumeLabel(float volume)
    {
        if (sfxVolumePercentText == null) return;
        sfxVolumePercentText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f)}%";
    }

    public void OnOpenRulesClicked()
    {
        PlayUiClick();
        if (rulesPanel != null)
        {
            rulesPanel.transform.SetAsLastSibling();
            rulesPanel.SetActive(true);
        }
    }

    public void OnCloseRulesClicked()
    {
        PlayUiClick();
        if (rulesPanel != null) rulesPanel.SetActive(false);
    }

    public void OnToggleMuteClicked()
    {
        var audio = GetAudioManager();
        if (audio != null)
        {
            audio.ToggleMute();
            if (!audio.IsMuted) audio.PlayButtonClick();
        }
        else
        {
            bool nextMuted = PlayerPrefs.GetInt(AudioManager.MutePrefKey, 0) == 0;
            PlayerPrefs.SetInt(AudioManager.MutePrefKey, nextMuted ? 1 : 0);
            PlayerPrefs.Save();
        }
        RefreshMuteLabel();
    }

    public void RefreshMuteLabel()
    {
        if (muteButtonText == null) return;
        var audio = GetAudioManager();
        bool isMuted = audio != null ? audio.IsMuted : PlayerPrefs.GetInt(AudioManager.MutePrefKey, 0) == 1;
        muteButtonText.text = isMuted ? "SFX: OFF" : "SFX: ON";
    }

    private AudioManager GetAudioManager()
    {
        if (GameManager.Instance != null)
        {
            var gmAudio = GameManager.Instance.GetAudioManager();
            if (gmAudio != null) return gmAudio;
        }
        return AudioManager.Instance;
    }

    private void PlayUiClick()
    {
        GetAudioManager()?.PlayButtonClick();
    }

    public void OnExitGameClicked()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region GUI Methods

    public void DisablePlayerHand()
    {
        if (playerHandContentHolder == null) return;
        for (int i = playerHandContentHolder.childCount - 1; i >= 0; i--)
        {
            Card_UI card_UI = playerHandContentHolder.GetChild(i).GetComponent<Card_UI>();
            if (card_UI != null)
            {
                if (card_UI.CardButtonRef != null)
                {
                    card_UI.CardButtonRef.onClick.RemoveAllListeners();
                    card_UI.CardButtonRef.interactable = false;
                }
                if (card_UI.CoverImageRef != null)
                {
                    card_UI.CoverImageRef.enabled = true;
                }
            }
        }
    }

    public void DisplayDialogue(string message)
    {
        if (dialogueText != null) dialogueText.text = message;
    }

    public void SetUnoButtonActive(bool active)
    {
        if (unoButton != null) unoButton.gameObject.SetActive(active);
    }

    public void SetEndTurnButtonActive(bool active)
    {
        if (endTurnButton != null) endTurnButton.gameObject.SetActive(active);
    }

    public void SetDrawDeckButtonInteractable(bool interactable)
    {
        if (drawDeckButton != null) drawDeckButton.interactable = interactable;
    }

    public void UpdateActiveColorIndicator(string colorName)
    {
        if (activeColorIndicator == null) return;

        activeColorIndicator.color = Colors.GetUnoIndicatorColor(colorName, out bool hasValidColor);
        activeColorIndicator.enabled = hasValidColor;

        if (hasValidColor && !string.Equals(lastActiveColor, colorName, StringComparison.Ordinal))
        {
            if (colorPulseCoroutine != null)
            {
                StopCoroutine(colorPulseCoroutine);
                colorPulseCoroutine = null;
            }
            if (gameObject.activeInHierarchy && activeColorIndicator.gameObject.activeInHierarchy)
            {
                colorPulseCoroutine = StartCoroutine(PulseActiveColorIndicator());
            }
            else
            {
                activeColorIndicator.transform.localScale = Vector3.one;
            }
        }
        else if (!hasValidColor)
        {
            if (colorPulseCoroutine != null)
            {
                StopCoroutine(colorPulseCoroutine);
                colorPulseCoroutine = null;
            }
            activeColorIndicator.transform.localScale = Vector3.one;
        }

        lastActiveColor = hasValidColor ? colorName : string.Empty;
    }

    private IEnumerator PulseActiveColorIndicator()
    {
        if (activeColorIndicator == null) yield break;

        Transform target = activeColorIndicator.transform;
        target.localScale = Vector3.one * 1.25f;
        const float duration = 0.22f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (activeColorIndicator == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            target.localScale = Vector3.Lerp(Vector3.one * 1.25f, Vector3.one, t);
            yield return null;
        }

        if (activeColorIndicator != null)
        {
            target.localScale = Vector3.one;
        }
        colorPulseCoroutine = null;
    }

    public void ShowPenaltyChoicePanel(int penaltyAmount, bool canChallenge, bool canStack)
    {
        EnsurePenaltyChoiceUI();
        if (penaltyChoicePanel == null) return;

        penaltyChoicePanel.transform.SetAsLastSibling();
        penaltyChoicePanel.SetActive(true);

        if (penaltyPromptText != null)
        {
            if (canChallenge && canStack)
                penaltyPromptText.text = $"Wild +4! Stack a +4, Challenge, or Accept +{penaltyAmount}?";
            else if (canChallenge)
                penaltyPromptText.text = $"Wild +4! Challenge or Accept +{penaltyAmount}?";
            else
                penaltyPromptText.text = $"Stack a matching card or Accept +{penaltyAmount}?";
        }

        if (acceptPenaltyButton != null)
        {
            acceptPenaltyButton.gameObject.SetActive(true);
            var btnLabel = acceptPenaltyButton.GetComponentInChildren<TMP_Text>();
            if (btnLabel != null) btnLabel.text = $"Accept (+{penaltyAmount})";
        }

        if (stackPenaltyButton != null)
        {
            stackPenaltyButton.gameObject.SetActive(canStack);
        }

        if (challengeWildFourButton != null)
        {
            challengeWildFourButton.gameObject.SetActive(canChallenge);
        }

        Transform hintTr = FindDeepChild(penaltyChoicePanel.transform, "PenaltyActionHint");
        if (hintTr != null)
        {
            var hintTmp = hintTr.GetComponent<TMP_Text>();
            if (hintTmp != null)
            {
                hintTmp.text = canStack
                    ? "Choose an action below (or Stack Card to pick from your hand)"
                    : "Choose Accept or Challenge to resolve this penalty";
            }
        }
    }

    public void HidePenaltyChoicePanel()
    {
        if (penaltyChoicePanel != null) penaltyChoicePanel.SetActive(false);
    }

    private void EnsurePenaltyChoiceUI()
    {
        if (penaltyChoicePanel != null)
        {
            if (stackPenaltyButton == null)
            {
                stackPenaltyButton = FindDeepChild(penaltyChoicePanel.transform, "StackPenaltyButton")?.GetComponent<Button>();
            }
            BindRuntimeClickIfNeeded(acceptPenaltyButton, OnAcceptPenaltyClicked);
            BindRuntimeClickIfNeeded(challengeWildFourButton, OnChallengeWildFourClicked);
            BindRuntimeClickIfNeeded(stackPenaltyButton, OnStackPenaltyClicked);
            return;
        }

        if (GameplayUIRef == null) return;

        // Runtime fallback panel so penalty/challenge flow never fails if scene hooks are not wired yet
        GameObject panelGO = new GameObject("PenaltyChoicePanel_Fallback", typeof(RectTransform), typeof(Image));
        panelGO.transform.SetParent(GameplayUIRef.transform, false);
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(560f, 190f);
        panelRect.anchoredPosition = new Vector2(0f, 0f);
        Image panelBg = panelGO.GetComponent<Image>();
        panelBg.color = new Color(0.08f, 0.10f, 0.14f, 0.92f);

        GameObject promptGO = new GameObject("PenaltyPromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        promptGO.transform.SetParent(panelGO.transform, false);
        RectTransform promptRect = promptGO.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.05f, 0.52f);
        promptRect.anchorMax = new Vector2(0.95f, 0.92f);
        promptRect.offsetMin = Vector2.zero;
        promptRect.offsetMax = Vector2.zero;
        TextMeshProUGUI promptTmp = promptGO.GetComponent<TextMeshProUGUI>();
        promptTmp.alignment = TextAlignmentOptions.Center;
        promptTmp.fontSize = 24f;
        promptTmp.color = Color.white;

        acceptPenaltyButton = CreateFallbackButton(panelGO.transform, "AcceptPenaltyButton", "Accept Penalty",
            new Vector2(-175f, -35f), new Color(0.80f, 0.24f, 0.24f, 1f));
        acceptPenaltyButton.onClick.AddListener(OnAcceptPenaltyClicked);

        stackPenaltyButton = CreateFallbackButton(panelGO.transform, "StackPenaltyButton", "Stack Card",
            new Vector2(0f, -35f), new Color(0.09f, 0.64f, 0.29f, 1f));
        stackPenaltyButton.onClick.AddListener(OnStackPenaltyClicked);

        challengeWildFourButton = CreateFallbackButton(panelGO.transform, "ChallengeWildFourButton", "Challenge +4",
            new Vector2(175f, -35f), new Color(0.18f, 0.52f, 0.85f, 1f));
        challengeWildFourButton.onClick.AddListener(OnChallengeWildFourClicked);

        penaltyPromptText = promptTmp;
        penaltyChoicePanel = panelGO;
        penaltyChoicePanel.SetActive(false);
    }

    private Button CreateFallbackButton(Transform parent, string objectName, string label, Vector2 anchoredPos, Color bgColor)
    {
        GameObject btnGO = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(parent, false);
        RectTransform rect = btnGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 54f);
        rect.anchoredPosition = anchoredPos;

        Image img = btnGO.GetComponent<Image>();
        img.color = bgColor;

        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 22f;
        tmp.color = Color.white;

        return btnGO.GetComponent<Button>();
    }

    private static void BindRuntimeClickIfNeeded(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null) return;
        if (button.onClick.GetPersistentEventCount() > 0) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private static void BindRuntimeSliderIfNeeded(Slider slider, UnityEngine.Events.UnityAction<float> action)
    {
        if (slider == null || action == null) return;
        if (slider.onValueChanged.GetPersistentEventCount() > 0) return;
        slider.onValueChanged.RemoveAllListeners();
        slider.onValueChanged.AddListener(action);
    }

    private static Transform FindDeepChild(Transform parent, string targetName)
    {
        if (parent == null || string.IsNullOrEmpty(targetName)) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName) return child;
            Transform nested = FindDeepChild(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }

    private void OnUnoClicked()
    {
        if (Time.timeScale <= 0f || IsBlockingModalOpen() || GameManager.Instance == null || GameManager.Instance.GetTurnManager() == null) return;
        var player = GameManager.Instance.GetTurnManager().GetCurrentPlayer();
        if (player == null) return;
        GameManager.Instance.NotifyUnoCalled(player);
        SetUnoButtonActive(false);
    }

    public void DisplayGameOver(
        string winnerName,
        int roundPoints,
        MatchMode matchMode,
        int roundNumber,
        IReadOnlyDictionary<string, int> scores,
        bool isWaitingForNextRound)
    {
        if (gameOverPanel != null) gameOverPanel.enabled = true;
        if (sortHandButton != null) sortHandButton.interactable = false;

        if (winnerNameText != null)
        {
            if (matchMode == MatchMode.Points500)
            {
                if (isWaitingForNextRound)
                {
                    winnerNameText.text = $"Round {roundNumber} Winner: {winnerName} (+{roundPoints} pts)";
                }
                else
                {
                    int totalScore = (scores != null && scores.TryGetValue(winnerName, out int score)) ? score : roundPoints;
                    winnerNameText.text = $"{winnerName} Wins the Match! ({totalScore} pts)";
                }
            }
            else
            {
                winnerNameText.text = roundPoints > 0
                    ? $"{winnerName} Won! (+{roundPoints} pts)"
                    : $"{winnerName} Won!";
            }
        }

        if (scoreboardText != null)
        {
            scoreboardText.text = FormatScoreboard(scores, roundPoints);
        }

        UpdateEndScreenCards(winnerName, scores);

        if (playAgainButtonText != null)
        {
            playAgainButtonText.text = isWaitingForNextRound ? "Next Round" : "Play Again!";
        }
    }

    private void UpdateEndScreenCards(string winnerName, IReadOnlyDictionary<string, int> scores)
    {
        if (endScreenStandingCards == null || endScreenStandingCards.Count == 0) return;

        var ranked = BuildRankedStandings(winnerName, scores);
        int activeCount = Mathf.Min(ranked.Count, endScreenStandingCards.Count);

        if (endScreenStandingsGrid != null)
        {
            endScreenStandingsGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            endScreenStandingsGrid.constraintCount = activeCount == 4 ? 2 : Mathf.Clamp(activeCount, 1, 3);
        }

        for (int i = 0; i < endScreenStandingCards.Count; i++)
        {
            EndScreenStandingCard card = endScreenStandingCards[i];
            if (card == null || card.CardRoot == null) continue;

            if (i >= activeCount)
            {
                card.CardRoot.SetActive(false);
                continue;
            }

            card.CardRoot.SetActive(true);
            var entry = ranked[i];
            bool isTopRank = i == 0;
            bool isHuman = string.Equals(entry.name, "You", StringComparison.Ordinal) ||
                           !entry.name.StartsWith("AI", StringComparison.OrdinalIgnoreCase);

            if (card.BorderImage != null) card.BorderImage.color = isTopRank ? EndGoldColor : EndSteelBorderColor;
            if (card.BackgroundImage != null) card.BackgroundImage.color = isTopRank ? EndGoldFillColor : EndNavyFillColor;
            if (card.RankBadgeImage != null) card.RankBadgeImage.color = isTopRank ? EndGoldColor : EndSlateBadgeColor;
            if (card.RankText != null)
            {
                card.RankText.text = $"#{i + 1}";
                card.RankText.color = isTopRank ? EndDarkInkColor : EndLightSlateColor;
            }

            if (card.AvatarImage != null)
            {
                Sprite chosen = isTopRank && crownAvatarSprite != null
                    ? crownAvatarSprite
                    : (isHuman && humanAvatarSprite != null ? humanAvatarSprite : botAvatarSprite);
                card.AvatarImage.sprite = chosen;
                card.AvatarImage.enabled = chosen != null;
                card.AvatarImage.color = isTopRank ? EndGoldColor : (isHuman ? EndLightSlateColor : Color.white);
            }

            if (card.PlayerNameText != null)
            {
                card.PlayerNameText.text = entry.name;
                card.PlayerNameText.color = isTopRank ? Color.white : EndIceSlateColor;
            }

            if (card.ScoreText != null)
            {
                card.ScoreText.text = $"{entry.score} pts";
                card.ScoreText.color = isTopRank ? EndGoldColor : Color.white;
            }
        }
    }

    private List<(string name, int score, int order, bool isWinner)> BuildRankedStandings(
        string winnerName,
        IReadOnlyDictionary<string, int> scores)
    {
        var entries = new List<(string name, int score, int order, bool isWinner)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var playerManager = GameManager.Instance != null ? GameManager.Instance.GetPlayerManager() : null;
        int order = 0;

        if (playerManager != null && playerManager.Players != null)
        {
            foreach (var player in playerManager.Players)
            {
                if (player == null || string.IsNullOrEmpty(player.Name) || !seen.Add(player.Name)) continue;
                int score = (scores != null && scores.TryGetValue(player.Name, out int val)) ? val : 0;
                entries.Add((player.Name, score, order++, string.Equals(player.Name, winnerName, StringComparison.Ordinal)));
            }
        }

        if (scores != null)
        {
            foreach (var kvp in scores)
            {
                if (string.IsNullOrEmpty(kvp.Key) || !seen.Add(kvp.Key)) continue;
                entries.Add((kvp.Key, kvp.Value, order++, string.Equals(kvp.Key, winnerName, StringComparison.Ordinal)));
            }
        }

        entries.Sort((a, b) =>
        {
            int cmp = b.score.CompareTo(a.score);
            if (cmp != 0) return cmp;
            cmp = b.isWinner.CompareTo(a.isWinner);
            if (cmp != 0) return cmp;
            return a.order.CompareTo(b.order);
        });

        return entries;
    }

    private string FormatScoreboard(IReadOnlyDictionary<string, int> scores, int roundPoints)
    {
        if (scores == null || scores.Count == 0)
        {
            return roundPoints > 0 ? $"+{roundPoints} pts" : string.Empty;
        }

        var entries = new List<string>();
        var playerManager = GameManager.Instance != null ? GameManager.Instance.GetPlayerManager() : null;
        if (playerManager != null && playerManager.Players != null && playerManager.Players.Count > 0)
        {
            foreach (var player in playerManager.Players)
            {
                if (player == null || string.IsNullOrEmpty(player.Name)) continue;
                int score = scores.TryGetValue(player.Name, out int val) ? val : 0;
                entries.Add($"{player.Name}: {score}");
            }
        }
        else
        {
            foreach (var kvp in scores)
            {
                entries.Add($"{kvp.Key}: {kvp.Value}");
            }
        }

        return string.Join(" | ", entries);
    }

    public void ShowDirectionIndicator(bool reversed)
    {
        if (directionIndicator == null) return;
        directionIndicator.sprite = reversed ? reverseDirectionSprite : normalDirectionSprite;
        directionIndicator.gameObject.SetActive(true);

        if (directionIndicatorCoroutine != null)
        {
            StopCoroutine(directionIndicatorCoroutine);
            directionIndicatorCoroutine = null;
        }
        if (gameObject.activeInHierarchy)
        {
            directionIndicatorCoroutine = StartCoroutine(HideDirectionIndicatorAfterDelay(2f));
        }
    }

    private IEnumerator HideDirectionIndicatorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (directionIndicator != null)
        {
            directionIndicator.gameObject.SetActive(false);
        }
        directionIndicatorCoroutine = null;
    }

    #endregion

}
