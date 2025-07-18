// PlayerManager.cs
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    private List<IPlayer> players = new List<IPlayer>();

    public List<IPlayer> Players => players;

    public void InitializePlayers(int numberOfAIPlayers)
    {
        players.Clear();
        // Create Human Player
        players.Add(PlayerFactory.CreatePlayer(PlayerType.Human, "You"));

        // Create AI Players
        for (int i = 0; i < numberOfAIPlayers; i++)
        {
            players.Add(PlayerFactory.CreatePlayer(PlayerType.AI, $"AI Player {i + 1}"));
            GameManager.Instance.GetUIManager().aiPlayerProfiles[i].AIPlayerNamesTexts.text = $"AI Player {i + 1}";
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
            var UIRef = GameManager.Instance.GetUIManager().aiPlayerProfiles.Find(x => x.AIPlayerNamesTexts.text == player.Name);
            if (UIRef != null)
            {
                UIRef.AIPlayerHandTexts.text = player.CardsLeft.ToString();
            }
        }
    }
}