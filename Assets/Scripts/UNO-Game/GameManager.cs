using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    #region Variables

    [SerializeField] private UIManager uiManager;
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private CardDatabase cardDatabase;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private VfxManager vfxManager;

    [Header("Sprint 3 Match Settings")]
    [SerializeField] private int targetWinScore = 500;

    private int pendingDrawCount = 0;
    public CardType_UNO pendingPenaltyType = CardType_UNO.Number;
    private bool skipNextPlayer = false;
    private Dictionary<IPlayer, bool> unoCalled = new Dictionary<IPlayer, bool>();

    private int lastAiPlayersCount = 1;
    private Coroutine stateMachineCoroutine;

    // Sprint 3 match & round progression state
    private int currentRound = 1;
    private readonly Dictionary<string, int> playerScores = new Dictionary<string, int>();
    private PenaltyStackingRule activeStackingRule = PenaltyStackingRule.Matching;
    private MatchMode activeMatchMode = MatchMode.QuickMatch;
    private AiDifficulty activeAiDifficulty = AiDifficulty.Standard;
    private bool isWaitingForNextRound = false;

    // Wild Draw Four bluff & challenge state (5B)
    private IPlayer lastWildDrawFourPlayer;
    private bool lastWildDrawFourWasLegal;
    private bool wildDrawFourChallenged;
    private bool penaltyChoiceResolved;
    private bool penaltyChallengeChosen;

    public string CurrentColor { get; private set; }
    public Card TopDiscardCard => deckManager != null ? deckManager.TopDiscardCard : null;
    public int PendingDrawCount => pendingDrawCount;
    public bool IsMatchActive => currentState != GameState.GameOver;
    public bool IsPenaltyChoiceOpen { get; private set; }
    public IPlayer LastWildDrawFourPlayer => lastWildDrawFourPlayer;
    public bool LastWildDrawFourWasLegal => lastWildDrawFourWasLegal;
    public int CurrentRound => currentRound;
    public IReadOnlyDictionary<string, int> PlayerScores => playerScores;
    public PenaltyStackingRule ActiveStackingRule => activeStackingRule;
    public MatchMode ActiveMatchMode => activeMatchMode;
    public AiDifficulty ActiveAiDifficulty => activeAiDifficulty;
    public int TargetWinScore => targetWinScore > 0 ? targetWinScore : 500;
    public bool IsWaitingForNextRound => isWaitingForNextRound;

    // Game State Machine
    private enum GameState
    {
        Setup,
        PlayerTurn,
        PenaltyProcessing,
        CardEffect,
        GameOver
    }
    private GameState currentState = GameState.GameOver;
    private IPlayer currentPlayer;

    public DeckManager GetDeckManager() => deckManager;
    public PlayerManager GetPlayerManager() => playerManager;
    public TurnManager GetTurnManager() => turnManager;
    public UIManager GetUIManager() => uiManager;
    public CardDatabase CardDB => cardDatabase;
    public AudioManager GetAudioManager() => ActiveAudio;
    private AudioManager ActiveAudio => audioManager != null ? audioManager : AudioManager.Instance;
    public VfxManager GetVfxManager() => ActiveVfx;
    private VfxManager ActiveVfx => vfxManager != null ? vfxManager : VfxManager.Instance;

    public bool HasCalledUno(IPlayer player)
    {
        return player != null && unoCalled.TryGetValue(player, out bool called) && called;
    }

    public void PlayDrawSfx()
    {
        ActiveAudio?.PlayDraw();
    }

    #endregion

    #region Unity Default Methods

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    #endregion

    #region Game Management Methods

    public void StartGame(int aiPlayersCount)
    {
        StartGame(aiPlayersCount, PenaltyStackingRule.Matching, MatchMode.QuickMatch, AiDifficulty.Standard);
    }

    public void StartGame(
        int aiPlayersCount,
        PenaltyStackingRule stackingRule,
        MatchMode matchMode,
        AiDifficulty aiDifficulty)
    {
        StopGame();
        lastAiPlayersCount = Mathf.Clamp(aiPlayersCount, 1, 5);
        activeStackingRule = stackingRule;
        activeMatchMode = matchMode;
        activeAiDifficulty = aiDifficulty;
        currentRound = 1;
        isWaitingForNextRound = false;

        InitializeRound();
        InitializeMatchScores();
    }

    public void StartNextRound()
    {
        ResetRoundState();
        currentRound++;
        isWaitingForNextRound = false;

        InitializeRound();
        EnsureMatchScoreEntries();
    }

    public void RestartGame()
    {
        StartGame(lastAiPlayersCount, activeStackingRule, activeMatchMode, activeAiDifficulty);
    }

    public void StopGame()
    {
        ResetRoundState();
        currentRound = 1;
        playerScores.Clear();
        isWaitingForNextRound = false;
    }

    private void InitializeRound()
    {
        CurrentColor = "";
        if (uiManager != null) uiManager.Initialize();
        if (deckManager != null) deckManager.InitializeDeck();
        if (playerManager != null) playerManager.InitializePlayers(lastAiPlayersCount, activeAiDifficulty);
        currentState = GameState.Setup;
        stateMachineCoroutine = StartCoroutine(StateMachine());
    }

    private void InitializeMatchScores()
    {
        playerScores.Clear();
        EnsureMatchScoreEntries();
    }

    private void EnsureMatchScoreEntries()
    {
        if (playerManager == null || playerManager.Players == null) return;
        foreach (var player in playerManager.Players)
        {
            if (player != null && !string.IsNullOrEmpty(player.Name) && !playerScores.ContainsKey(player.Name))
            {
                playerScores[player.Name] = 0;
            }
        }
    }

    private void ResetRoundState()
    {
        StopAllCoroutines();
        stateMachineCoroutine = null;
        currentState = GameState.GameOver;
        Time.timeScale = 1f;

        pendingDrawCount = 0;
        pendingPenaltyType = CardType_UNO.Number;
        skipNextPlayer = false;
        unoCalled.Clear();
        lastWildDrawFourPlayer = null;
        lastWildDrawFourWasLegal = false;
        wildDrawFourChallenged = false;
        IsPenaltyChoiceOpen = false;
        penaltyChoiceResolved = false;
        penaltyChallengeChosen = false;
        currentPlayer = null;
        CurrentColor = "";

        if (deckManager != null) deckManager.ClearPiles();
        ActiveVfx?.StopAllVfx();
        if (uiManager != null)
        {
            uiManager.SetActivePlayerHighlight(null);
            uiManager.ResetGameplayUI();
        }
    }

    public bool CanHumanDrawCard()
    {
        if (currentState != GameState.PlayerTurn) return false;
        if (Time.timeScale <= 0f) return false;
        if (pendingDrawCount > 0 || IsPenaltyChoiceOpen) return false;
        if (currentPlayer is not HumanPlayer human || human.HasDrawnThisTurn) return false;
        if (uiManager == null || uiManager.HasHumanPlayerMadeMove() || uiManager.IsWildColorChooserOpen() || uiManager.IsBlockingModalOpen()) return false;
        return true;
    }

    public void OnHumanAcceptPenalty()
    {
        if (!IsPenaltyChoiceOpen) return;
        penaltyChallengeChosen = false;
        penaltyChoiceResolved = true;
    }

    public void OnHumanChallengeWildFour()
    {
        if (!IsPenaltyChoiceOpen) return;
        penaltyChallengeChosen = true;
        penaltyChoiceResolved = true;
    }

    public void ResetUnoStatus(IPlayer player)
    {
        if (player == null) return;
        unoCalled[player] = false;
        if (uiManager != null) uiManager.UpdatePlayerCardCount(player, false);
    }

    private IEnumerator StateMachine()
    {
        while (currentState != GameState.GameOver)
        {
            switch (currentState)
            {
                case GameState.Setup:
                    yield return StartCoroutine(SetupGame());
                    break;

                case GameState.PlayerTurn:
                    yield return StartCoroutine(HandlePlayerTurn());
                    break;

                case GameState.PenaltyProcessing:
                    yield return StartCoroutine(HandlePenalty());
                    break;

                case GameState.CardEffect:
                    yield return StartCoroutine(ProcessCardEffects());
                    break;
            }
            yield return null;
        }
    }

    private IEnumerator SetupGame()
    {
        Debug.Log("GameFlowManager: Starting game setup.");
        playerManager.DealInitialCards(deckManager);

        // Find valid non-wild starting card
        Card firstDiscardCard = null;
        int attempts = 0;
        const int maxAttempts = 100;

        while (attempts < maxAttempts)
        {
            firstDiscardCard = deckManager.DrawCard();
            if (firstDiscardCard == null) break;

            if (!firstDiscardCard.IsWild)
            {
                break;
            }

            // Return wild card to bottom of deck so discard pile starts cleanly
            deckManager.Deck.Add(firstDiscardCard);
            firstDiscardCard = null;
            attempts++;
        }

        if (firstDiscardCard == null)
        {
            firstDiscardCard = new Card(0, "Red", CardType_UNO.Number);
            Debug.LogWarning("Using fallback starting card");
        }

        deckManager?.DiscardCard(firstDiscardCard);
        CurrentColor = firstDiscardCard.Color;
        uiManager?.UpdateDiscardPileDisplay(firstDiscardCard);
        uiManager?.UpdateActiveColorIndicator(CurrentColor);

        // Initialize UNO tracking
        unoCalled.Clear();
        foreach (var player in playerManager.Players)
        {
            unoCalled[player] = false;
        }

        turnManager.Initialize(playerManager.Players);
        currentState = GameState.PlayerTurn;
        yield break;
    }

    private IEnumerator HandlePlayerTurn()
    {
        currentPlayer = turnManager.GetCurrentPlayer();
        if (currentPlayer == null)
        {
            currentState = GameState.GameOver;
            yield break;
        }

        if (uiManager != null) uiManager.SetActivePlayerHighlight(currentPlayer);

        // Handle skip status
        if (skipNextPlayer)
        {
            Debug.Log($"{currentPlayer.Name} is skipped this turn.");
            uiManager?.DisplayDialogue($"{currentPlayer.Name} is skipped!");
            skipNextPlayer = false;
            turnManager.NextTurn();
            yield return new WaitForSeconds(0.5f);
            currentState = GameState.PlayerTurn;
            yield break;
        }

        string turnPrompt = string.Equals(currentPlayer.Name, "You", System.StringComparison.Ordinal)
            ? "Your turn!"
            : $"It's {currentPlayer.Name}'s turn!";
        uiManager?.DisplayDialogue(turnPrompt);
        uiManager?.UpdateActiveColorIndicator(CurrentColor);
        uiManager?.SetEndTurnButtonActive(false);
        uiManager?.HidePenaltyChoicePanel();

        // Human vs AI turn setup
        if (currentPlayer is HumanPlayer human)
        {
            human.ResetTurnState();
            uiManager?.SetHumanPlayerMadeMove(false);
            uiManager?.UpdatePlayerHandDisplay(human);
            uiManager?.SetDrawDeckButtonInteractable(pendingDrawCount == 0);

            if (human.CardsLeft >= 2)
            {
                unoCalled[human] = false;
                bool showPreCallUno = human.CardsLeft == 2 && human.GetPlayableCards().Count > 0;
                uiManager?.SetUnoButtonActive(showPreCallUno);
            }
            else
            {
                uiManager?.SetUnoButtonActive(false);
            }
        }
        else
        {
            uiManager?.SetUnoButtonActive(false);
            uiManager?.SetDrawDeckButtonInteractable(false);
            uiManager?.DisablePlayerHand();
        }

        currentPlayer.TakeTurn();

        // Wait for player action
        if (currentPlayer is HumanPlayer)
        {
            while (uiManager != null && !uiManager.HasHumanPlayerMadeMove())
            {
                if (currentState == GameState.GameOver) yield break;
                yield return null;
            }
        }
        else if (currentPlayer is AiPlayer ai)
        {
            while (!ai.HasCompletedTurn)
            {
                if (currentState == GameState.GameOver) yield break;
                yield return null;
            }
        }

        uiManager?.DisablePlayerHand();
        uiManager?.SetDrawDeckButtonInteractable(false);
        uiManager?.SetEndTurnButtonActive(false);

        // Check win condition
        if (currentState == GameState.GameOver || currentPlayer.CardsLeft == 0)
        {
            HandlePlayerVictory(currentPlayer);
            yield break;
        }

        // Human-only UNO check (4B)
        if (currentPlayer is HumanPlayer)
        {
            yield return StartCoroutine(CheckHumanUnoAfterPlay(currentPlayer));
        }

        currentState = GameState.CardEffect;
    }

    private IEnumerator CheckHumanUnoAfterPlay(IPlayer player)
    {
        if (player is not HumanPlayer || player.CardsLeft != 1)
        {
            uiManager.SetUnoButtonActive(false);
            yield break;
        }

        if (unoCalled.TryGetValue(player, out bool alreadyCalled) && alreadyCalled)
        {
            uiManager.SetUnoButtonActive(false);
            yield break;
        }

        // 1.5s grace window with UNO button active after playing down to 1 card
        uiManager.SetUnoButtonActive(true);
        const float graceWindow = 1.5f;
        float elapsed = 0f;

        while (elapsed < graceWindow)
        {
            if (currentState == GameState.GameOver) yield break;
            if (unoCalled.TryGetValue(player, out bool calledNow) && calledNow)
            {
                uiManager.SetUnoButtonActive(false);
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        uiManager.SetUnoButtonActive(false);

        if (!unoCalled.TryGetValue(player, out bool finalCalled) || !finalCalled)
        {
            for (int i = 0; i < 2; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) player.AddCard(drawn);
            }
            if (player.CardsLeft >= 2) ResetUnoStatus(player);
            uiManager?.DisplayDialogue($"{player.Name} forgot to call UNO! +2 penalty");
            ActiveAudio?.PlayPenalty();
            ActiveVfx?.PlayPenaltyImpact(2);
            uiManager.UpdatePlayerCardCount(player);
            uiManager.UpdatePlayerHandDisplay(player);
            uiManager.DisablePlayerHand();
            yield return new WaitForSeconds(0.5f);
        }
    }

    private IEnumerator HandlePenalty()
    {
        IPlayer penaltyPlayer = turnManager.GetCurrentPlayer();
        if (penaltyPlayer == null)
        {
            currentState = GameState.GameOver;
            yield break;
        }

        currentPlayer = penaltyPlayer;
        if (uiManager != null) uiManager.SetActivePlayerHighlight(currentPlayer);
        bool canStack = penaltyPlayer is PlayerBase playerBase
            ? playerBase.HasStackableCard(pendingPenaltyType, activeStackingRule)
            : penaltyPlayer.HasStackableCard(pendingPenaltyType);
        bool canChallenge = pendingPenaltyType == CardType_UNO.Wild_DrawFour &&
                            !wildDrawFourChallenged &&
                            lastWildDrawFourPlayer != null &&
                            !ReferenceEquals(lastWildDrawFourPlayer, penaltyPlayer);

        if (penaltyPlayer is AiPlayer ai)
        {
            uiManager.DisablePlayerHand();
            uiManager.SetDrawDeckButtonInteractable(false);
            uiManager.DisplayDialogue($"{ai.Name} faces a +{pendingDrawCount} penalty...");
            yield return new WaitForSeconds(0.6f);

            if (canStack)
            {
                int nextCardsLeft = turnManager != null && turnManager.GetNextPlayer() != null
                    ? turnManager.GetNextPlayer().CardsLeft
                    : int.MaxValue;
                Card stackCard = ai.ChooseStackCardForPenalty(pendingPenaltyType, activeStackingRule, nextCardsLeft);

                if (stackCard != null)
                {
                    ai.PlayCard(stackCard);
                    if (currentState == GameState.GameOver || ai.CardsLeft == 0)
                    {
                        HandlePlayerVictory(ai);
                        yield break;
                    }
                    currentState = GameState.CardEffect;
                    yield break;
                }
            }

            if (canChallenge && ai.ShouldChallengeWildDrawFour(lastWildDrawFourPlayer))
            {
                ResolveWildDrawFourChallenge(ai);
                yield return new WaitForSeconds(0.6f);
                yield break;
            }

            ApplyPendingPenaltyDraws(ai);
            yield return new WaitForSeconds(0.4f);
            currentState = GameState.CardEffect;
            yield break;
        }

        if (penaltyPlayer is HumanPlayer human)
        {
            uiManager.SetDrawDeckButtonInteractable(false);
            uiManager.SetEndTurnButtonActive(false);

            if (!canStack && !canChallenge)
            {
                ApplyPendingPenaltyDraws(human);
                uiManager.UpdatePlayerHandDisplay(human);
                uiManager.DisablePlayerHand();
                yield return new WaitForSeconds(0.5f);
                currentState = GameState.CardEffect;
                yield break;
            }

            human.ResetTurnState();
            uiManager.SetHumanPlayerMadeMove(false);
            IsPenaltyChoiceOpen = true;
            penaltyChoiceResolved = false;
            penaltyChallengeChosen = false;

            if (canStack)
            {
                uiManager.UpdatePlayerHandDisplay(human, pendingPenaltyType);
                if (human.CardsLeft >= 2)
                {
                    unoCalled[human] = false;
                    uiManager.SetUnoButtonActive(human.CardsLeft == 2);
                }
            }
            else
            {
                uiManager.DisablePlayerHand();
            }

            uiManager.ShowPenaltyChoicePanel(pendingDrawCount, canChallenge, canStack);
            uiManager.DisplayDialogue(canChallenge
                ? $"Wild +4! Challenge, stack, or accept +{pendingDrawCount}."
                : $"Play a {pendingPenaltyType} to stack or accept +{pendingDrawCount}.");

            while (!uiManager.HasHumanPlayerMadeMove() && !penaltyChoiceResolved)
            {
                if (currentState == GameState.GameOver) yield break;
                yield return null;
            }

            IsPenaltyChoiceOpen = false;
            uiManager.HidePenaltyChoicePanel();
            uiManager.SetUnoButtonActive(false);
            uiManager.DisablePlayerHand();
            uiManager.SetDrawDeckButtonInteractable(false);

            if (uiManager.HasHumanPlayerMadeMove() && !penaltyChoiceResolved)
            {
                if (currentState == GameState.GameOver || human.CardsLeft == 0)
                {
                    HandlePlayerVictory(human);
                    yield break;
                }
                yield return StartCoroutine(CheckHumanUnoAfterPlay(human));
                currentState = GameState.CardEffect;
                yield break;
            }

            if (penaltyChallengeChosen && canChallenge)
            {
                ResolveWildDrawFourChallenge(human);
                yield return new WaitForSeconds(0.6f);
                yield break;
            }

            ApplyPendingPenaltyDraws(human);
            uiManager.UpdatePlayerHandDisplay(human);
            uiManager.DisablePlayerHand();
            yield return new WaitForSeconds(0.4f);
            currentState = GameState.CardEffect;
            yield break;
        }

        // Fallback safety for custom IPlayer types
        ApplyPendingPenaltyDraws(penaltyPlayer);
        currentState = GameState.CardEffect;
    }

    private void ApplyPendingPenaltyDraws(IPlayer target)
    {
        if (target == null) return;

        int drawTotal = pendingDrawCount;
        uiManager?.DisplayDialogue($"{target.Name} draws {drawTotal} cards!");
        ActiveAudio?.PlayPenalty();
        ActiveVfx?.PlayPenaltyImpact(drawTotal);
        if (deckManager != null)
        {
            for (int i = 0; i < drawTotal; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) target.AddCard(drawn);
            }
        }
        if (target.CardsLeft >= 2) ResetUnoStatus(target);

        pendingDrawCount = 0;
        pendingPenaltyType = CardType_UNO.Number;
        lastWildDrawFourPlayer = null;
        wildDrawFourChallenged = false;
    }

    private void ResolveWildDrawFourChallenge(IPlayer challenger)
    {
        if (challenger == null || lastWildDrawFourPlayer == null)
        {
            ApplyPendingPenaltyDraws(challenger);
            currentState = GameState.CardEffect;
            return;
        }

        var outcome = RuleEngine.ResolveWildDrawFourChallenge(lastWildDrawFourWasLegal, pendingDrawCount);
        ActiveAudio?.PlayChallengeResult(outcome.challengerKeepsTurn);
        ActiveVfx?.PlayPenaltyImpact(outcome.challengerKeepsTurn ? outcome.blufferDrawCount : outcome.challengerDrawCount);

        if (outcome.challengerKeepsTurn)
        {
            for (int i = 0; i < outcome.blufferDrawCount; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) lastWildDrawFourPlayer.AddCard(drawn);
            }
            if (lastWildDrawFourPlayer.CardsLeft >= 2) ResetUnoStatus(lastWildDrawFourPlayer);
            if (lastWildDrawFourPlayer is HumanPlayer)
            {
                uiManager?.UpdatePlayerHandDisplay(lastWildDrawFourPlayer);
                uiManager?.DisablePlayerHand();
            }
            uiManager?.DisplayDialogue(
                $"{challenger.Name} won the challenge! {lastWildDrawFourPlayer.Name} draws {outcome.blufferDrawCount}!");
        }
        else
        {
            for (int i = 0; i < outcome.challengerDrawCount; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) challenger.AddCard(drawn);
            }
            if (challenger.CardsLeft >= 2) ResetUnoStatus(challenger);
            if (challenger is HumanPlayer)
            {
                uiManager?.UpdatePlayerHandDisplay(challenger);
                uiManager?.DisablePlayerHand();
            }
            uiManager?.DisplayDialogue(
                $"{challenger.Name} lost the challenge! {challenger.Name} draws {outcome.challengerDrawCount}!");
        }

        pendingDrawCount = 0;
        pendingPenaltyType = CardType_UNO.Number;
        wildDrawFourChallenged = true;
        lastWildDrawFourPlayer = null;

        currentState = outcome.challengerKeepsTurn ? GameState.PlayerTurn : GameState.CardEffect;
    }

    private IEnumerator ProcessCardEffects()
    {
        if (currentState == GameState.GameOver) yield break;

        // Turn Order Fix (3B): Advance to victim BEFORE transitioning to PenaltyProcessing
        if (pendingDrawCount > 0)
        {
            turnManager.NextTurn();
            yield return new WaitForSeconds(0.5f);
            currentState = GameState.PenaltyProcessing;
            yield break;
        }

        turnManager.NextTurn();
        yield return new WaitForSeconds(0.5f);
        currentState = GameState.PlayerTurn;
    }

    public void ProcessPlayedCard(IPlayer player, Card card, string chosenColor)
    {
        if (player == null || card == null) return;

        // Capture Wild Draw Four legality BEFORE updating CurrentColor or DiscardPile (5B)
        if (card.Type == CardType_UNO.Wild_DrawFour)
        {
            lastWildDrawFourPlayer = player;
            lastWildDrawFourWasLegal = RuleEngine.IsValidWildDrawFour(player, TopDiscardCard, CurrentColor);
            wildDrawFourChallenged = false;
        }

        CurrentColor = chosenColor;
        string cardType = card.Type == CardType_UNO.Number ? $"{card.Color} {card.Number}" : $"{card.Color} {card.Type}";
        uiManager?.DisplayDialogue($"{player.Name} played {cardType}");
        deckManager?.DiscardCard(card);
        uiManager?.UpdateDiscardPileDisplay(card);
        uiManager?.UpdateActiveColorIndicator(CurrentColor);
        ActiveAudio?.PlayCard();
        ActiveVfx?.PlayCardBurst(card.Color);
        ApplyCardEffect(player, card);

        // AI automatically calls UNO when playing down to 1 card (4B)
        if (player is AiPlayer && player.CardsLeft == 1)
        {
            NotifyUnoCalled(player);
        }

        if (player is HumanPlayer)
        {
            uiManager?.UpdatePlayerHandDisplay(player);
            uiManager?.DisablePlayerHand();
        }

        if (player.CardsLeft == 0)
        {
            HandlePlayerVictory(player);
        }
    }

    private void HandlePlayerVictory(IPlayer winner)
    {
        if (currentState == GameState.GameOver) return;
        currentState = GameState.GameOver;
        IsPenaltyChoiceOpen = false;
        StopAllCoroutines();
        stateMachineCoroutine = null;

        string winnerName = winner != null ? winner.Name : "Player";
        int roundPoints = RuleEngine.CalculateRoundPoints(winner, playerManager != null ? playerManager.Players : null);

        if (!playerScores.ContainsKey(winnerName))
        {
            playerScores[winnerName] = 0;
        }
        playerScores[winnerName] += roundPoints;

        int winnerTotalScore = playerScores[winnerName];
        bool isMatchOver = activeMatchMode == MatchMode.QuickMatch || winnerTotalScore >= TargetWinScore;
        isWaitingForNextRound = !isMatchOver;

        if (uiManager != null)
        {
            uiManager.SetActivePlayerHighlight(null);
            uiManager.SetUnoButtonActive(false);
            uiManager.SetEndTurnButtonActive(false);
            uiManager.SetDrawDeckButtonInteractable(false);
            uiManager.HidePenaltyChoicePanel();
            uiManager.DisplayGameOver(winnerName, roundPoints, activeMatchMode, currentRound, playerScores, isWaitingForNextRound);
        }

        ActiveAudio?.PlayVictory();
        ActiveVfx?.PlayVictoryConfetti();
    }

    private void ApplyCardEffect(IPlayer player, Card card)
    {
        switch (card.Type)
        {
            case CardType_UNO.Skip:
                skipNextPlayer = true;
                uiManager?.DisplayDialogue($"{player.Name} skipped next player!");
                ActiveAudio?.PlaySkip();
                break;

            case CardType_UNO.Reverse:
                if (playerManager != null && playerManager.Players.Count == 2)
                {
                    skipNextPlayer = true; // Acts as skip in 2-player
                    uiManager?.DisplayDialogue($"{player.Name} skipped next player!");
                    ActiveAudio?.PlaySkip();
                }
                else
                {
                    ReverseGameDirection();
                    uiManager?.DisplayDialogue($"{player.Name} reversed direction!");
                    ActiveAudio?.PlayReverse();
                }
                break;

            case CardType_UNO.DrawTwo:
                pendingDrawCount = pendingDrawCount > 0 ? pendingDrawCount + 2 : 2;
                pendingPenaltyType = CardType_UNO.DrawTwo;
                uiManager?.DisplayDialogue($"{player.Name} added +2 cards to draw pile!");
                break;

            case CardType_UNO.Wild_ColorChange:
                uiManager?.DisplayDialogue($"{player.Name} chose {CurrentColor}!");
                break;

            case CardType_UNO.Wild_DrawFour:
                pendingDrawCount = pendingDrawCount > 0 ? pendingDrawCount + 4 : 4;
                pendingPenaltyType = CardType_UNO.Wild_DrawFour;
                uiManager?.DisplayDialogue($"{player.Name} chose {CurrentColor} (+4)!");
                break;
        }
    }

    public void NotifyUnoCalled(IPlayer player)
    {
        if (player == null) return;
        unoCalled[player] = true;
        if (uiManager != null)
        {
            uiManager.DisplayDialogue($"{player.Name} called UNO!");
            uiManager.UpdatePlayerCardCount(player, true);
        }
        ActiveAudio?.PlayUno();
        ActiveVfx?.PlayUnoBurst();
    }

    public void ReverseGameDirection()
    {
        if (turnManager == null) return;
        turnManager.ReverseDirection();
        uiManager?.ShowDirectionIndicator(turnManager.IsReverseDirection);
    }

    public void SetWildColor(string color)
    {
        CurrentColor = color;
        uiManager?.UpdateActiveColorIndicator(CurrentColor);
        uiManager?.DisplayDialogue($"Wild color set to {color}!");
        ActiveVfx?.PlayWildColorWave(CurrentColor);
    }

    /// <summary>
    /// Refreshes the human player's hand view consistent with current turn/penalty/drawn state.
    /// </summary>
    public void RefreshHumanHandDisplay(HumanPlayer human)
    {
        if (human == null || uiManager == null) return;

        bool isHumansTurn = turnManager != null && ReferenceEquals(turnManager.GetCurrentPlayer(), human);
        if (!isHumansTurn || uiManager.HasHumanPlayerMadeMove())
        {
            uiManager.UpdatePlayerHandDisplay(human);
            uiManager.DisablePlayerHand();
            return;
        }

        if (pendingDrawCount > 0)
        {
            if (human.HasStackableCard(pendingPenaltyType, activeStackingRule))
            {
                uiManager.UpdatePlayerHandDisplay(human, pendingPenaltyType);
            }
            else
            {
                uiManager.UpdatePlayerHandDisplay(human);
                uiManager.DisablePlayerHand();
            }
        }
        else if (human.HasDrawnThisTurn && human.DrawnPlayableCard != null)
        {
            uiManager.UpdatePlayerHandDisplay(human, null, human.DrawnPlayableCard);
        }
        else
        {
            uiManager.UpdatePlayerHandDisplay(human);
        }
    }

    #endregion
}
