public class Card
{
    public int Number { get; private set; }
    public string Color { get; private set; }
    public CardType_UNO Type { get; private set; }
    public bool IsWild => Type == CardType_UNO.Wild || Type == CardType_UNO.WildDrawFour;

    public Card(int number, string color, CardType_UNO type)
    {
        Number = number;
        Color = color;
        Type = type;
    }

    public void ChangeColor(string newColor)
    {
        if (IsWild) Color = newColor;
    }
}

public enum CardType_UNO
{
    Number,
    Skip,
    Reverse,
    DrawTwo,
    Wild,
    WildDrawFour
}