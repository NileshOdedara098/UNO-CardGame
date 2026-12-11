using System.Linq;

public static class RuleEngine
{
    public static bool CanPlay(Card card, Card topCard, string currentColor)
    {
        if (card == null) return false;
        if (card.IsWild) return true; // Wild cards are always playable
        if (!string.IsNullOrEmpty(currentColor) && card.Color == currentColor) return true; // Color matches current color
        if (topCard == null) return false;
        if (card.Type == CardType_UNO.Number && topCard.Type == CardType_UNO.Number && card.Number == topCard.Number) return true; // Number matches
        if (card.Type == topCard.Type && card.Type != CardType_UNO.Number) return true; // Action type matches (Skip, Reverse, Draw Two)
        return false;
    }

    public static bool CanStackPenalty(Card card, CardType_UNO pendingPenaltyType)
    {
        if (card == null) return false;
        if (pendingPenaltyType != CardType_UNO.DrawTwo && pendingPenaltyType != CardType_UNO.Wild_DrawFour)
        {
            return false;
        }
        return card.Type == pendingPenaltyType;
    }

    public static bool IsValidWildDrawFour(IPlayer player, Card topCard, string currentColor)
    {
        if (player == null || player.Hand == null) return true;
        return !player.Hand.Any(c => c != null && c.Type != CardType_UNO.Wild_DrawFour && CanPlay(c, topCard, currentColor));
    }

    public static (int blufferDrawCount, int challengerDrawCount, bool challengerKeepsTurn) ResolveWildDrawFourChallenge(
        bool wasLegal,
        int pendingDrawCount)
    {
        int safePenalty = pendingDrawCount > 0 ? pendingDrawCount : 4;
        if (!wasLegal)
        {
            return (safePenalty, 0, true);
        }
        return (0, safePenalty + 2, false);
    }
}
