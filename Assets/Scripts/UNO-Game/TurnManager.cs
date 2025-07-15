using UnityEngine;
using System.Collections.Generic; // Added for player list

public class TurnManager : MonoBehaviour
{
    // [SerializeField] private GameFlowManager gameFlowManager; // Dependency

    private bool reverseDirection = false; // Renamed for clarity
    private int currentPlayerIndex = 0;
    private List<IPlayer> players; // Needs to be set by PlayerManager or GameFlowManager

    public int CurrentPlayerIndex => currentPlayerIndex;
    public bool IsReverseDirection => reverseDirection;

    public void Initialize(List<IPlayer> gamePlayers) // Initialize with players
    {
        players = gamePlayers;
        currentPlayerIndex = 0; // Start with the first player
        reverseDirection = false;
        Debug.Log("TurnManager initialized.");
    }

    public void StartGame()
    {
        Debug.Log("TurnManager: Game started. Current player: " + players[currentPlayerIndex].Name);
        // Trigger the first player's turn (via GameFlowManager)
        // gameFlowManager.StartPlayerTurn(players[currentPlayerIndex]);
    }

    public void NextTurn()
    {
        if (players == null || players.Count == 0) return;

        if (reverseDirection)
        {
            currentPlayerIndex--;
            if (currentPlayerIndex < 0)
            {
                currentPlayerIndex = players.Count - 1;
            }
        }
        else
        {
            currentPlayerIndex++;
            if (currentPlayerIndex >= players.Count)
            {
                currentPlayerIndex = 0;
            }
        }
        Debug.Log("Next turn. Current player: " + players[currentPlayerIndex].Name);
        // Notify GameFlowManager to start the new player's turn
        // gameFlowManager.StartPlayerTurn(players[currentPlayerIndex]);
    }

    public void ReverseDirection()
    {
        reverseDirection = !reverseDirection;
        Debug.Log($"Turn direction reversed. Current direction: {(reverseDirection ? "Reverse" : "Normal")}");
    }

    public IPlayer GetCurrentPlayer()
    {
        if (players != null && players.Count > 0)
        {
            return players[currentPlayerIndex];
        }
        return null;
    }
}