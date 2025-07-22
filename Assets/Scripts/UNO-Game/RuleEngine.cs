using System.Linq;

public static class RuleEngine
{
    public static bool CanPlay(Card card, Card topCard, string currentColor)
    {
        if (card.IsWild) return true;
        else if (card.Type != CardType_UNO.Wild_DrawFour &&
            (card.Type == topCard.Type &&
            card.Number == topCard.Number))
            return true;
        else if ((card.Type == CardType_UNO.Number
            && topCard.Type == CardType_UNO.Number)
            && card.Color == currentColor)
            return true;
        else
        {
            return false;
        }
    }

    public static bool IsValidWildDrawFour(IPlayer player, Card topCard, string currentColor)
    {
        // Player cannot play Wild Draw Four if they have a matching color card
        return !player.Hand.Any(c => c.Color == currentColor && c.Type != CardType_UNO.Wild_DrawFour);
    }
}