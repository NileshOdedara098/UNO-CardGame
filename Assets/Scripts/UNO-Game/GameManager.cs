using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private UIManager uiManager;
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private CardDatabase cardDatabase;

    private int pendingDrawCount = 0;
    private CardType_UNO pendingPenaltyType = CardType_UNO.Number;
    private bool skipNextPlayer = false;
    private Dictionary<IPlayer, bool> unoCalled = new Dictionary<IPlayer, bool>();

    public string CurrentColor { get; private set; }
    public Card TopDiscardCard => deckManager.TopDiscardCard;

    // Game State Machine
    private enum GameState
    {
        Setup,
        PlayerTurn,
        PenaltyProcessing,
        CardEffect,
        GameOver
    }
    private GameState currentState = GameState.Setup;
    private IPlayer currentPlayer;

    public DeckManager GetDeckManager() => deckManager;
    public PlayerManager GetPlayerManager() => playerManager;
    public TurnManager GetTurnManager() => turnManager;
    public UIManager GetUIManager() => uiManager;
    public CardDatabase CardDB => cardDatabase;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public void StartGame(int aiPlayersCount)
    {
        CurrentColor = "";
        uiManager.Initialize();
        deckManager.InitializeDeck();
        playerManager.InitializePlayers(aiPlayersCount);
        currentState = GameState.Setup;
        StartCoroutine(StateMachine());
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

        // Find valid starting card
        Card firstDiscardCard = null;
        int attempts = 0;
        int maxAttempts = 100;

        while (attempts < maxAttempts)
        {
            firstDiscardCard = deckManager.DrawCard();
            if (firstDiscardCard != null &&
                !firstDiscardCard.IsWild)
            {
                break;
            }
            deckManager.DiscardCard(firstDiscardCard); // Recycle invalid cards
            attempts++;
        }

        if (firstDiscardCard == null || attempts >= maxAttempts)
        {
            firstDiscardCard = new Card(0, "Red", CardType_UNO.Number);
            Debug.LogWarning("Using fallback starting card");
        }

        deckManager.DiscardCard(firstDiscardCard);
        CurrentColor = firstDiscardCard.Color;
        uiManager.UpdateDiscardPileDisplay(firstDiscardCard);

        // Initialize UNO tracking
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

        // Handle skip status
        if (skipNextPlayer || currentPlayer.SkipStatus)
        {
            Debug.Log($"{currentPlayer.Name} is skipped this turn.");
            currentPlayer.SkipStatus = false;
            skipNextPlayer = false;
            turnManager.NextTurn();
            yield return new WaitForSeconds(0.5f);
            currentState = GameState.PlayerTurn;
            yield break;
        }

        uiManager.DisplayDialogue($"It's {currentPlayer.Name}'s turn!");
        uiManager.SetUnoButtonActive(false);

        // Human player UI setup
        if (currentPlayer is HumanPlayer)
        {
            uiManager.SetHumanPlayerMadeMove(false);
            uiManager.UpdatePlayerHandDisplay(
                currentPlayer,
                pendingDrawCount > 0 ? pendingPenaltyType : null
            );
            
            bool hasPlayableCards = currentPlayer.GetPlayableCards().Any();
            uiManager.EnableEndTurnButton(!hasPlayableCards);
        }
        else
        {
            uiManager.DisablePlayerHand();
        }

        // Track strategy for AI players
        if (currentPlayer is AiPlayer aiPlayer)
        {
            aiPlayer.currentStrategy = aiPlayer.GetBestStrategy();
        }

        currentPlayer.TakeTurn();

        // Wait for player action
        if (currentPlayer is HumanPlayer)
        {
            Debug.Log("Waiting for human player input...");
            while (!uiManager.HasHumanPlayerMadeMove())
            {
                yield return null;
            }
        }
        else if (currentPlayer is AiPlayer)
        {
            yield return new WaitForSeconds(1.5f);
        }

        // Check win condition
        if (currentPlayer.CardsLeft == 0)
        {
            // Only check UNO if player actually has 0 cards
            CheckUno(currentPlayer);

            // Re-check card count after potential penalty
            if (currentPlayer.CardsLeft == 0)
            {
                Debug.Log($"{currentPlayer.Name} has won the game!");
                uiManager.DisplayGameOver(currentPlayer.Name);
                currentState = GameState.GameOver;
                yield break;
            }
        }

        if (currentPlayer.CardsLeft == 1 && !unoCalled[currentPlayer])
        {
            // Penalty if not called
            DrawCardsToPlayer(currentPlayer, 2);
            uiManager.DisplayDialogue($"{currentPlayer.Name} forgot to call UNO! +2 penalty");

            // Update UI immediately
            GameManager.Instance.GetUIManager().UpdatePlayerCardCount(currentPlayer);
        }

        // Move to next state
        currentState = GameState.CardEffect;
    }

    private IEnumerator HandlePenalty()
    {
        IPlayer penaltyPlayer = turnManager.GetCurrentPlayer();

        // Reset skip flag BEFORE processing penalty
        bool shouldSkip = skipNextPlayer;
        skipNextPlayer = false;

        if (penaltyPlayer.HasStackableCard(pendingPenaltyType))
        {
            if (penaltyPlayer is AiPlayer ai)
            {
                Card stackCard = ai.Hand.First(c =>
                    c.Type == pendingPenaltyType &&
                    ai.CanPlayCard(c));
                ai.PlayCard(stackCard);
            }
            else if (penaltyPlayer is HumanPlayer human)
            {
                uiManager.HighlightStackableCards(pendingPenaltyType);
                uiManager.DisplayDialogue($"Play a {pendingPenaltyType} card to stack!");
                yield return new WaitUntil(() => uiManager.humanPlayerMadeMove);
            }

            // END TURN IMMEDIATELY AFTER STACKING
            turnManager.NextTurn();
            currentState = GameState.PlayerTurn;
            yield break;
        }
        else
        {
            // Draw penalty cards for the player
            uiManager.DisplayDialogue($"{penaltyPlayer.Name} draws {pendingDrawCount} cards!");
            for (int i = 0; i < pendingDrawCount; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) penaltyPlayer.AddCard(drawn);
                yield return new WaitForSeconds(0.2f);
            }
            pendingDrawCount = 0;
            pendingPenaltyType = CardType_UNO.Number;
        }

        // Only skip after penalty if flag was set
        if (shouldSkip)
        {
            turnManager.NextTurn();
        }

        currentState = GameState.PlayerTurn;
    }

    private IEnumerator ProcessCardEffects()
    {
        yield return new WaitForSeconds(0.5f);

        bool shouldSkip = skipNextPlayer;
        skipNextPlayer = false;  // Reset flag BEFORE advancing turn

        // Advance turn BEFORE penalty processing
        turnManager.NextTurn();

        // Handle skip immediately after turn advancement
        if (shouldSkip)
        {
            turnManager.NextTurn();
        }

        // Move to penalty processing if needed
        if (pendingDrawCount > 0)
        {
            currentState = GameState.PenaltyProcessing;
        }
        else
        {
            currentState = GameState.PlayerTurn;
        }
    }

    public void ProcessPlayedCard(IPlayer player, Card card, string chosenColor = null)
    {
        // Handle color FIRST
        if (card.IsWild)
        {
            CurrentColor = chosenColor ?? (player as AiPlayer)?.ChooseMostCommonColor() ?? "Red";
        }
        else
        {
            CurrentColor = card.Color;
        }

        string cardType = card.Type == CardType_UNO.Number ?
            $"{card.Color} {card.Number}" :
            $"{card.Color} {card.Type}";

        uiManager.DisplayDialogue($"{player.Name} played {cardType}");

        deckManager.DiscardCard(card);
        uiManager.UpdateDiscardPileDisplay(card);
        ApplyCardEffect(player, card);

        // Check for UNO call opportunity
        if (player.CardsLeft == 1)
        {
            unoCalled[player] = false;
            if (player is HumanPlayer)
            {
                uiManager.SetUnoButtonActive(true);
            }
        }
    }

    private void ApplyCardEffect(IPlayer player, Card card)
    {
        switch (card.Type)
        {
            case CardType_UNO.Skip:
                skipNextPlayer = true;
                uiManager.DisplayDialogue($"{player.Name} skipped next player!");
                break;

            case CardType_UNO.Reverse:
                uiManager.DisplayDialogue($"{player.Name} reversed direction!");
                ReverseGameDirection();
                break;

            case CardType_UNO.DrawTwo:
                if (pendingPenaltyType == CardType_UNO.DrawTwo)
                {
                    pendingDrawCount += 2;
                }
                else
                {
                    pendingDrawCount = 2;
                    pendingPenaltyType = CardType_UNO.DrawTwo;
                }
                skipNextPlayer = true;
                uiManager.DisplayDialogue($"{player.Name} added +2 cards to draw pile!");
                break;

            case CardType_UNO.Wild_ColorChange:
                uiManager.DisplayDialogue($"{player.Name} chose {CurrentColor}!");
                break;

            case CardType_UNO.Wild_DrawFour:
                if (pendingPenaltyType == CardType_UNO.Wild_DrawFour)
                {
                    pendingDrawCount += 4;
                }
                else
                {
                    pendingDrawCount = 4;
                    pendingPenaltyType = CardType_UNO.Wild_DrawFour;
                }
                skipNextPlayer = true;
                uiManager.DisplayDialogue($"{player.Name} added +4 cards to draw pile!");
                break;
        }
    }

    public void NotifyUnoCalled(IPlayer player)
    {
        if (unoCalled.ContainsKey(player))
        {
            unoCalled[player] = true;
            uiManager.DisplayDialogue($"{player.Name} called UNO!");
        }
    }

    private void CheckUno(IPlayer player)
    {
        if (player.CardsLeft != 0) return;

        if (!unoCalled.ContainsKey(player) || !unoCalled[player])
        {
            // Penalty for not calling UNO
            for (int i = 0; i < 2; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) player.AddCard(drawn);
            }
            uiManager.DisplayDialogue($"{player.Name} forgot to call UNO! +2 penalty");
        }
    }

    public void ReverseGameDirection()
    {
        turnManager.ReverseDirection();
        uiManager.ShowDirectionIndicator(turnManager.IsReverseDirection);
    }

    public void DrawCardsToPlayer(IPlayer player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Card drawn = deckManager.DrawCard();
            if (drawn != null) player.AddCard(drawn);
        }
    }

    public void SetWildColor(string color)
    {
        CurrentColor = color;
        uiManager.DisplayDialogue($"Wild color set to {color}!");
    }
}