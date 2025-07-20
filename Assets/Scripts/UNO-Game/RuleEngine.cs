using System.Linq;

public static class RuleEngine
{
    public static bool CanPlay(Card card, Card topCard, string currentColor)
    {
        // Wild cards are always playable
        if (card.IsWild) return true;

        // Match current color
        if (card.Color == currentColor) return true;

        // Match top card's number (for number cards)
        if (card.Type == CardType_UNO.Number && topCard.Type == CardType_UNO.Number)
            return card.Number == topCard.Number;

        // Match action type
        if (card.Type == topCard.Type) return true;

        return false;
    }

    public static bool IsValidWildDrawFour(IPlayer player, Card topCard, string currentColor)
    {
        // Player must have NO playable non-wild cards
        return !player.Hand.Any(c =>
            !c.IsWild &&
            CanPlay(c, topCard, currentColor)
        );
    }
}