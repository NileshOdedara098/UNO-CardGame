// EffectManager.cs
using UnityEngine;

public class EffectManager : MonoBehaviour
{
    // Reference to GameFlowManager to trigger game state changes
    [SerializeField] private GameManager gameManager;

    public void ApplyCardEffect(IPlayer player, Card card, GameManager gameManager)
    {
        switch (card.Type)
        {
            case CardType_UNO.Skip:
                Debug.Log($"Applying Skip effect by {player.Name}'s play.");
                gameManager.SkipNextPlayerTurn();
                break;
            case CardType_UNO.Reverse:
                Debug.Log($"Applying Reverse effect by {player.Name}'s play.");
                gameManager.ReverseGameDirection();
                break;
            case CardType_UNO.Wild_DrawTwo:
                Debug.Log($"Applying Draw Two effect by {player.Name}'s play.");
                gameManager.DrawCardsToNextPlayer(2);
                break;
            case CardType_UNO.Wild_ColorChange:
                Debug.Log($"Applying Wild effect by {player.Name}'s play. Color chosen: {card.Color}");
                gameManager.SetWildColor(card.Color); // Wild card changes current game color
                break;
            case CardType_UNO.Wild_DrawFour:
                Debug.Log($"Applying Wild Draw Four effect by {player.Name}'s play. Color chosen: {card.Color}");
                gameManager.DrawCardsToNextPlayer(4);
                gameManager.SetWildColor(card.Color); // Wild card changes current game color
                break;
            case CardType_UNO.Number:
            default:
                Debug.Log($"No special effect for {card.Color} {card.Number}.");
                break;
        }
    }
}