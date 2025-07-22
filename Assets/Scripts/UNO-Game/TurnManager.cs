using UnityEngine;
using System.Collections.Generic;

public class TurnManager : MonoBehaviour
{    
    private bool reverseDirection = false; 
    private int currentPlayerIndex = 0;
    private List<IPlayer> players; 

    public int CurrentPlayerIndex => currentPlayerIndex;
    public bool IsReverseDirection => reverseDirection;

    public void Initialize(List<IPlayer> gamePlayers) 
    {
        players = gamePlayers;
        currentPlayerIndex = 0; 
        reverseDirection = false;
        Debug.Log("TurnManager initialized.");
    }

    public void StartGame()
    {
        Debug.Log("TurnManager: Game started. Current player: " + players[currentPlayerIndex].Name);        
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
    }

    public void ReverseDirection()
    {
        reverseDirection = !reverseDirection;
        // Visual feedback
        GameManager.Instance.GetUIManager().ShowDirectionIndicator(reverseDirection);
    }

    public IPlayer GetCurrentPlayer()
    {
        if (players != null && players.Count > 0)
        {
            return players[currentPlayerIndex];
        }
        return null;
    }

    public IPlayer GetNextPlayer()
    {
        int playerCount = players.Count;
        if (playerCount == 0) return null;

        int currentIndex = players.IndexOf(players[currentPlayerIndex]);
        int nextIndex;

        // If reverse direction, decrement, else increment
        if (IsReverseDirection)
        {
            nextIndex = (currentIndex - 1 + playerCount) % playerCount;
        }
        else
        {
            nextIndex = (currentIndex + 1) % playerCount;
        }

        return players[nextIndex];
    }
}