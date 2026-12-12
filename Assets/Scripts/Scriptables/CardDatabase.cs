using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "CardDatabase", menuName = "Card Database")]
public class CardDatabase : ScriptableObject
{
    public List<CardData_UNO> cardData;
    public Sprite SkipSignSprite;
    public Sprite ReverseSignSprite;
    public Sprite ColorChangeSprite;
    public Sprite DrawTwoCardsSprite;
    public Sprite DrawFourCardsSprite;

    public CardData_UNO GetCardData(int number, string color)
    {
        if (cardData == null) return null;
        return cardData.Find(c => c != null && c.number == number && c.color == color);
    }

    public List<Card> CreateFullDeck()
    {
        if (cardData == null) return new List<Card>();
        return cardData
            .Where(data => data != null)
            .Select(data => new Card(data.number, data.color, data.Type))
            .ToList();
    }
}