using System.Collections;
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
    private CardType_UNO pendingPenaltyType = CardType_UNO.Number; // Track penalty type
    private bool skipNextPlayer = false;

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
                firstDiscardCard.Type != CardType_UNO.Wild_ColorChange &&
                firstDiscardCard.Type != CardType_UNO.Wild_DrawFour)
            {
                break;
            }
            attempts++;
        }

        if (firstDiscardCard == null || attempts >= maxAttempts)
        {
            // Create valid fallback card
            firstDiscardCard = new Card(0, "Red", CardType_UNO.Number);
            Debug.LogWarning("Using fallback starting card");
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

            if (pendingDrawCount > 0)
            {
                if (currentPlayer.HasStackableCard(pendingPenaltyType))
                {
                    // Player can stack the penalty
                    if (currentPlayer is AiPlayer ai)
                    {
                        Card stackCard = ai.Hand.First(c => c.Type == pendingPenaltyType && ai.CanPlayCard(c));
                        ai.PlayCard(stackCard);
                    }
                    else if (currentPlayer is HumanPlayer human)
                    {
                        // For human, UI should highlight stackable cards
                        uiManager.DisplayDialogue($"Play a {pendingPenaltyType} card to stack!");
                        yield return new WaitUntil(() => uiManager.humanPlayerMadeMove);
                    }
                }
                else
                {
                    // Player must draw penalty cards
                    uiManager.DisplayDialogue($"{currentPlayer.Name} draws {pendingDrawCount} cards!");
                    for (int i = 0; i < pendingDrawCount; i++)
                    {
                        Card drawn = deckManager.DrawCard();
                        if (drawn != null) currentPlayer.AddCard(drawn);
                    }
                    pendingDrawCount = 0;
                    pendingPenaltyType = CardType_UNO.Number;
                    turnManager.NextTurn();
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }
            }

            // Handle skip status
            if (skipNextPlayer || currentPlayer.SkipStatus)
            {
                Debug.Log($"{currentPlayer.Name} is skipped this turn.");
                currentPlayer.SkipStatus = false;
                skipNextPlayer = false;
                turnManager.NextTurn();
                yield return new WaitForSeconds(0.5f);
                continue;
            }

            uiManager.DisplayDialogue($"It's {currentPlayer.Name}'s turn!");
            // Disable human hand if not their turn
            if (currentPlayer is HumanPlayer)
            {
                uiManager.SetHumanPlayerMadeMove(false);
                uiManager.UpdatePlayerHandDisplay(
                    currentPlayer,
                    pendingDrawCount > 0 ? pendingPenaltyType : null
                );
            }
            else
            {
                uiManager.DisablePlayerHand();
            }
            yield return new WaitForSeconds(1.0f);

            // Track strategy for AI players
            IAiStrategy aiStrategy = null;
            if (currentPlayer is AiPlayer aiPlayer)
            {
                aiStrategy = aiPlayer.currentStrategy;
            }

            currentPlayer.TakeTurn();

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
                yield return new WaitForSeconds(1.0f);
            }

            // Disable hand after turn ends
            uiManager.DisablePlayerHand();
            
            if (currentPlayer.CardsLeft == 0)
            {
                Debug.Log($"{currentPlayer.Name} has won the game!");
                uiManager.DisplayGameOver(currentPlayer.Name);
                yield break;
            }            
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

        // Always update current color based on card
        CurrentColor = card.IsWild ? CurrentColor : card.Color;

        deckManager.DiscardCard(card);
        uiManager.UpdateDiscardPileDisplay(card);
        ApplyCardEffect(player, card);
    }

    // GameManager.cs - ApplyCardEffect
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
                    pendingDrawCount += 2; // Stack +2
                }
                else
                {
                    pendingDrawCount = 2; // New penalty
                    pendingPenaltyType = CardType_UNO.DrawTwo;
                }
                skipNextPlayer = true;
                uiManager.DisplayDialogue($"{player.Name} added +2 cards to draw pile!");
                break;
            case CardType_UNO.Wild_ColorChange:
                uiManager.DisplayDialogue($"{player.Name} chose {card.Color}!");
                break;
            case CardType_UNO.Wild_DrawFour:
                if (pendingPenaltyType == CardType_UNO.Wild_DrawFour)
                {
                    pendingDrawCount += 4; // Stack +4
                }
                else
                {
                    pendingDrawCount = 4; // New penalty
                    pendingPenaltyType = CardType_UNO.Wild_DrawFour;
                }
                skipNextPlayer = true;
                uiManager.DisplayDialogue($"{player.Name} added +4 cards to draw pile!");
                break;
            default:
                Debug.Log($"No special effect for {card.Color} {card.Number}.");
                break;
        }
    }

    public void ProcessAiDrawCard(AiPlayer aiPlayer)
    {       
        uiManager.DisplayDialogue($"{aiPlayer.Name} drew a card");
    }

    public void ReverseGameDirection()
    {
        turnManager.ReverseDirection();
        uiManager.DisplayDialogue("Direction Reversed!");
    }

    public void SkipNextPlayerTurn()
    {
        IPlayer nextPlayer = turnManager.GetNextPlayer();
        if (nextPlayer != null)
        {
            nextPlayer.SkipStatus = true;
            uiManager.DisplayDialogue($"{nextPlayer.Name}'s turn will be skipped!");
        }
    }

    public void DrawCardsToNextPlayer(int count)
    {
        IPlayer nextPlayer = turnManager.GetNextPlayer();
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
        Debug.Log($"Wild color changed to: {color}");
        uiManager.DisplayDialogue($"Wild color set to {color}!");
    }

}