using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static class PlayerFactory
    {
        public static IPlayer CreatePlayer(PlayerType type, string name)
        {
            return CreatePlayer(type, name, AiDifficulty.Standard);
        }

        public static IPlayer CreatePlayer(PlayerType type, string name, AiDifficulty aiDifficulty)
        {
            return type switch
            {
                PlayerType.Human => new HumanPlayer(name),
                PlayerType.AI => new AiPlayer(name, aiDifficulty),
                _ => throw new ArgumentException("Invalid player type")
            };
        }
    }

    public enum PlayerType { Human, AI }

    private List<IPlayer> players = new List<IPlayer>();

    public IReadOnlyList<IPlayer> Players => players;

    public void InitializePlayers(int numberOfAIPlayers)
    {
        InitializePlayers(numberOfAIPlayers, AiDifficulty.Standard);
    }

    public void InitializePlayers(int numberOfAIPlayers, AiDifficulty aiDifficulty)
    {
        int clampedAI = Mathf.Clamp(numberOfAIPlayers, 1, 5);
        players.Clear();

        // Create Human Player
        players.Add(PlayerFactory.CreatePlayer(PlayerType.Human, "You"));

        // Create AI Players (1..5)
        for (int i = 0; i < clampedAI; i++)
        {
            players.Add(PlayerFactory.CreatePlayer(PlayerType.AI, $"AI Player {i + 1}", aiDifficulty));
        }

        // Update UI profiles: activate 0..clampedAI, deactivate unused slots
        var uiManager = GameManager.Instance != null ? GameManager.Instance.GetUIManager() : null;
        if (uiManager != null && uiManager.PlayerProfiles != null)
        {
            for (int i = 0; i < uiManager.PlayerProfiles.Count; i++)
            {
                var profile = uiManager.PlayerProfiles[i];
                if (profile == null) continue;

                if (i < players.Count)
                {
                    if (profile.PlayerProfileGO != null) profile.PlayerProfileGO.SetActive(true);
                    if (profile.PlayerNamesTexts != null) profile.PlayerNamesTexts.text = players[i].Name;
                    if (profile.PlayerHandTexts != null) profile.PlayerHandTexts.text = "0";
                }
                else
                {
                    if (profile.PlayerProfileGO != null) profile.PlayerProfileGO.SetActive(false);
                }
            }
        }

        Debug.Log($"PlayerManager initialized with {players.Count} players.");
    }

    public void DealInitialCards(DeckManager deckManager, int cardsPerPlayer = 7)
    {
        if (deckManager == null) return;

        foreach (var player in players)
        {
            for (int i = 0; i < cardsPerPlayer; i++)
            {
                Card drawnCard = deckManager.DrawCard();
                if (drawnCard != null)
                {
                    player.AddCard(drawnCard);
                }
            }
            Debug.Log($"{player.Name} received {player.CardsLeft} cards.");
        }
    }
}
