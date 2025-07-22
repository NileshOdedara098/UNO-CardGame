using System.Linq;

public static class RuleEngine
{
    public static bool CanPlay(Card card, Card topCard, string currentColor)
    {
        if (card.IsWild) return true; // Wild cards are always playable
        if (card.Color == currentColor) return true; // Color matches current color
        if (card.Number == topCard.Number) return true; // Number matches
        if (card.Type == topCard.Type && card.Type != CardType_UNO.Number) return true; // Action type matches (Skip, Reverse, Draw Two)
        return false;
    }

    public static bool IsValidWildDrawFour(IPlayer player, Card topCard, string currentColor)
    {
        return !player.Hand.Any(c => c.Type != CardType_UNO.Wild_DrawFour && CanPlay(c, topCard, currentColor));
    }
}