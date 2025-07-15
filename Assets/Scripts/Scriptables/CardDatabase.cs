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
        return cardData.Find(c => c.number == number && c.color == color);
    }

    public List<Card> CreateFullDeck()
    {
        return cardData.Select(data =>
            new Card(data.number, data.color, data.Type)).ToList();
    }
}