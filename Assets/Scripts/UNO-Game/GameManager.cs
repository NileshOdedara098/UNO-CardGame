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

    public void ChangeColor(string newColor)
    {
        CurrentColor = newColor;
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
                firstDiscardCard.Type != CardType_UNO.Wild_ColorChange &&
                firstDiscardCard.Type != CardType_UNO.Wild_DrawFour)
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

            // Disable human hand if not their turn
            if (currentPlayer is HumanPlayer)
            {
                uiManager.SetPlayerHandInteractable(true);
                uiManager.SetHumanPlayerMadeMove(false);
            }
            else
            {
                uiManager.SetPlayerHandInteractable(false); // Disable cards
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

            // Disable hand after turn ends
            uiManager.SetPlayerHandInteractable(false);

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
        // Add detailed play message
        string cardType = card.Type == CardType_UNO.Number ?
            $"{card.Color} {card.Number}" :
            $"{card.Color} {card.Type}";

        uiManager.DisplayDialogue($"{player.Name} played {cardType}");

        if (card.IsWild)
        {
            // For wild cards, immediately update current color
            CurrentColor = card.Color;
        }
        else
        {
            // For normal cards, update current color to card's color
            CurrentColor = card.Color;
        }

        deckManager.DiscardCard(card);
        uiManager.UpdateDiscardPileDisplay(card);
        ApplyCardEffect(player, card);
    }

    private void ApplyCardEffect(IPlayer player, Card card)
    {
        switch (card.Type)
        {
            case CardType_UNO.Skip:
                uiManager.DisplayDialogue($"{player.Name} skipped next player!");
                SkipNextPlayerTurn();
                break;
            case CardType_UNO.Reverse:
                uiManager.DisplayDialogue($"{player.Name} reversed direction!");
                ReverseGameDirection();
                break;
            case CardType_UNO.Wild_DrawTwo:
                uiManager.DisplayDialogue($"{player.Name} forced next player to draw!");
                DrawCardsToNextPlayer(2);
                break;
            case CardType_UNO.Wild_ColorChange:
                uiManager.DisplayDialogue($"{player.Name} chose {card.Color}!");
                SetWildColor(card.Color);
                break;
            case CardType_UNO.Wild_DrawFour:
                uiManager.DisplayDialogue($"{player.Name} forced next player to draw!");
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
            uiManager.DisplayDialogue($"{aiPlayer.Name} drew a card");
            aiPlayer.AddCard(drawnCard);
        }
    }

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

}