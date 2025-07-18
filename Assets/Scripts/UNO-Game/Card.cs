[System.Serializable]
public class Card
{
    public int Number { get; private set; }
    public string Color { get; private set; }
    public CardType_UNO Type { get; private set; }
    public bool IsWild => Type == CardType_UNO.Wild_ColorChange || Type == CardType_UNO.Wild_DrawFour;

    public Card(int number, string color, CardType_UNO type)
    {
        Number = number;
        Color = color;
        Type = type;
    }   
}

public enum CardType_UNO
{
    Number,
    Skip,
    Reverse,
    Wild_DrawTwo,
    Wild_ColorChange,
    Wild_DrawFour
}