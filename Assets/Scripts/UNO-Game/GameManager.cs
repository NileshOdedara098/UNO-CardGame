using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private UIManager uiManager;
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private CardDatabase cardDatabase;

    public string CurrentColor { get; private set; }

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
        StartGameFlow();
    }

    private IPlayer currentPlayer;

    public void StartGameFlow()
    {
        Debug.Log("GameFlowManager: Starting game flow.");
        playerManager.DealInitialCards(deckManager);

        // Find a valid starting card (non-wild)
        Card firstDiscardCard = null;
        int attempts = 0;
        int maxAttempts = 100;

        while (attempts < maxAttempts)
        {
            firstDiscardCard = deckManager.DrawCard();
            if (firstDiscardCard != null &&
                firstDiscardCard.Type != CardType_UNO.Wild &&
                firstDiscardCard.Type != CardType_UNO.WildDrawFour)
            {
                break;
            }
            attempts++;
        }

        // Fallback if no valid card found
        if (firstDiscardCard == null || attempts >= maxAttempts)
        {
            firstDiscardCard = new Card(0, "Red", CardType_UNO.Number);
        }

        deckManager.DiscardCard(firstDiscardCard);
        CurrentColor = firstDiscardCard.Color;
        uiManager.UpdateDiscardPileDisplay(firstDiscardCard);

        IPlayer humanPlayer = playerManager.Players.Find(p => p is HumanPlayer);
        if (humanPlayer != null)
        {
            uiManager.UpdatePlayerHandDisplay(humanPlayer);
        }

        turnManager.Initialize(playerManager.Players);
        StartCoroutine(GameLoopCoroutine());
    }

    private IEnumerator GameLoopCoroutine()
    {
        while (true)
        {
            currentPlayer = turnManager.GetCurrentPlayer();
            if (currentPlayer == null) break;

            // Handle skip status
            if (currentPlayer.SkipStatus)
            {
                Debug.Log($"{currentPlayer.Name} is skipped this turn.");
                currentPlayer.SkipStatus = false;
                turnManager.NextTurn();
                yield return new WaitForSeconds(0.5f);
                continue;
            }

            uiManager.DisplayDialogue($"It's {currentPlayer.Name}'s turn!");
            yield return new WaitForSeconds(1.0f);

            // Reset human move flag BEFORE their turn starts
            if (currentPlayer is HumanPlayer)
            {
                uiManager.SetHumanPlayerMadeMove(false);
            }

            currentPlayer.TakeTurn();

            if (currentPlayer is HumanPlayer)
            {
                Debug.Log("Waiting for human player input...");
                while (!uiManager.HasHumanPlayerMadeMove())
                {
                    yield return null; // PREVENT FREEZE
                }
            }
            else if (currentPlayer is AiPlayer)
            {
                yield return new WaitForSeconds(1.0f);
            }

            // AFTER turn processing:
            if (currentPlayer.CardsLeft == 0)
            {
                Debug.Log($"{currentPlayer.Name} has won the game!");
                uiManager.DisplayGameOver(currentPlayer.Name);
                yield break; // Exit coroutine completely
            }

            // Move to next turn without recursion
            turnManager.NextTurn();
            yield return new WaitForSeconds(0.5f);
        }
    }

    public void ProcessPlayedCard(IPlayer player, Card card)
    {
        deckManager.DiscardCard(card);
        uiManager.UpdateDiscardPileDisplay(card);
        ApplyCardEffect(player, card); // Directly call effect handling
    }

    private void ApplyCardEffect(IPlayer player, Card card)
    {
        switch (card.Type)
        {
            case CardType_UNO.Skip:
                Debug.Log($"Applying Skip effect by {player.Name}'s play.");
                SkipNextPlayerTurn();
                break;
            case CardType_UNO.Reverse:
                Debug.Log($"Applying Reverse effect by {player.Name}'s play.");
                ReverseGameDirection();
                break;
            case CardType_UNO.DrawTwo:
                Debug.Log($"Applying Draw Two effect by {player.Name}'s play.");
                DrawCardsToNextPlayer(2);
                break;
            case CardType_UNO.Wild:
                Debug.Log($"Applying Wild effect by {player.Name}'s play. Color chosen: {card.Color}");
                SetWildColor(card.Color);
                break;
            case CardType_UNO.WildDrawFour:
                Debug.Log($"Applying Wild Draw Four effect by {player.Name}'s play. Color chosen: {card.Color}");
                DrawCardsToNextPlayer(4);
                SetWildColor(card.Color);
                break;
            case CardType_UNO.Number:
            default:
                Debug.Log($"No special effect for {card.Color} {card.Number}.");
                break;
        }
    }

    public void ProcessAiDrawCard(AiPlayer aiPlayer)
    {
        Card drawnCard = deckManager.DrawCard();
        if (drawnCard != null)
        {
            aiPlayer.AddCard(drawnCard);
        }
    }

    // Example methods for special card effects handled by EffectManager
    public void ReverseGameDirection()
    {
        turnManager.ReverseDirection();
        uiManager.DisplayDialogue("Direction Reversed!");
    }

    public void SkipNextPlayerTurn()
    {
        IPlayer nextPlayer = turnManager.GetCurrentPlayer(); // Get player who will be skipped
        if (nextPlayer != null)
        {
            nextPlayer.SkipStatus = true; // Mark as skipped
            uiManager.DisplayDialogue($"{nextPlayer.Name}'s turn will be skipped!");
        }
    }

    public void DrawCardsToNextPlayer(int count)
    {
        IPlayer nextPlayer = turnManager.GetCurrentPlayer(); // Get player to draw
        if (nextPlayer != null)
        {
            uiManager.DisplayDialogue($"{nextPlayer.Name} must draw {count} cards!");
            for (int i = 0; i < count; i++)
            {
                Card drawn = deckManager.DrawCard();
                if (drawn != null) nextPlayer.AddCard(drawn);
            }
        }
    }

    public void SetWildColor(string color)
    {
        CurrentColor = color;
        uiManager.DisplayDialogue($"Wild color set to {color}!");
    }

    public void CompleteWildCardSelection(string color)
    {
        // Get discard pile from DeckManager
        var discardPile = deckManager.DiscardPile;

        // Update the played card's color
        if (discardPile.Count > 0)
        {
            Card topCard = discardPile[^1];
            topCard.ChangeColor(color);
            uiManager.UpdateDiscardPileDisplay(topCard);
        }
        SetWildColor(color);
    }
}