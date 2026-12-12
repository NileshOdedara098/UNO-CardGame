using UnityEngine;
using System.Collections.Generic;

public class TurnManager : MonoBehaviour
{
    private bool reverseDirection = false;
    private int currentPlayerIndex = 0;
    private List<IPlayer> players;

    public int CurrentPlayerIndex => currentPlayerIndex;
    public bool IsReverseDirection => reverseDirection;

    public void Initialize(IReadOnlyList<IPlayer> gamePlayers)
    {
        players = gamePlayers != null ? new List<IPlayer>(gamePlayers) : new List<IPlayer>();
        currentPlayerIndex = 0;
        reverseDirection = false;
        Debug.Log("TurnManager initialized.");
    }

    public void StartGame()
    {
        if (players == null || players.Count == 0) return;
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
    }

    public void ReverseDirection()
    {
        reverseDirection = !reverseDirection;
    }

    public IPlayer GetCurrentPlayer()
    {
        if (players == null || players.Count == 0) return null;
        if (currentPlayerIndex < 0 || currentPlayerIndex >= players.Count)
        {
            currentPlayerIndex = 0;
        }
        return players[currentPlayerIndex];
    }

    public IPlayer GetNextPlayer()
    {
        if (players == null || players.Count == 0) return null;
        if (currentPlayerIndex < 0 || currentPlayerIndex >= players.Count)
        {
            currentPlayerIndex = 0;
        }

        int playerCount = players.Count;
        int nextIndex = reverseDirection
            ? (currentPlayerIndex - 1 + playerCount) % playerCount
            : (currentPlayerIndex + 1) % playerCount;

        return players[nextIndex];
    }
}
