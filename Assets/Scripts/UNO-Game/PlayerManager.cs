using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static class PlayerFactory
    {
        public static IPlayer CreatePlayer(PlayerType type, string name) 
        {
            return type switch
            {
                PlayerType.Human => new HumanPlayer(name),
                PlayerType.AI => new AiPlayer(name),
                _ => throw new ArgumentException("Invalid player type")
            };
        }
    }

    public enum PlayerType { Human, AI }

    private List<IPlayer> players = new List<IPlayer>();

    public List<IPlayer> Players => players;

    public void InitializePlayers(int numberOfAIPlayers)
    {
        players.Clear();
        // Create Human Player
        players.Add(PlayerFactory.CreatePlayer(PlayerType.Human, "You"));
        GameManager.Instance.GetUIManager().PlayerProfiles[0].PlayerNamesTexts.text = $"You";
        GameManager.Instance.GetUIManager().PlayerProfiles[0].PlayerProfileGO.SetActive(true);

        // Create AI Players
        for (int i = 0; i < numberOfAIPlayers; i++)
        {
            players.Add(PlayerFactory.CreatePlayer(PlayerType.AI, $"AI Player {i + 1}"));
            GameManager.Instance.GetUIManager().PlayerProfiles[i + 1].PlayerNamesTexts.text = $"AI Player {i + 1}";
            GameManager.Instance.GetUIManager().PlayerProfiles[i + 1].PlayerProfileGO.SetActive(true);
        }
        Debug.Log($"PlayerManager initialized with {players.Count} players.");
    }

    public void DealInitialCards(DeckManager deckManager, int cardsPerPlayer = 7)
    {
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
            var UIRef = GameManager.Instance.GetUIManager().PlayerProfiles.Find(x => x.PlayerNamesTexts.text.Equals(player.Name));
            UIRef.PlayerHandTexts.text = player.CardsLeft.ToString();
        }
    }
}