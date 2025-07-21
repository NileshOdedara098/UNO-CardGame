using System.Linq;

public static class RuleEngine
{
    public static bool CanPlay(Card card, Card topCard, string currentColor)
    {
        // Check for wild card
        if (card.IsWild) return true;

        // Check for color and number 
        if (card.Type != CardType_UNO.Wild_DrawFour &&
            (card.Type == topCard.Type &&
            card.Number == topCard.Number))
            return true;

        if (card.Color == currentColor) return true;
        return false;
    }

    public static bool IsValidWildDrawFour(IPlayer player, Card topCard, string currentColor)
    {
        // Player must have NO playable non-wild cards
        return !player.Hand.Any(c => CanPlay(c, topCard, currentColor));
    }
}