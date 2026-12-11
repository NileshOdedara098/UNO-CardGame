using System.Collections.Generic;
using System.Linq;

public enum PenaltyStackingRule
{
    Off,
    Matching,
    Escalating
}

public enum MatchMode
{
    QuickMatch,
    Points500
}

public enum AiDifficulty
{
    Casual,
    Standard,
    Tactical
}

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
        return CanStackPenalty(card, pendingPenaltyType, PenaltyStackingRule.Matching);
    }

    public static bool CanStackPenalty(Card card, CardType_UNO pendingPenaltyType, PenaltyStackingRule rule)
    {
        if (card == null) return false;
        if (pendingPenaltyType != CardType_UNO.DrawTwo && pendingPenaltyType != CardType_UNO.Wild_DrawFour)
        {
            return false;
        }

        switch (rule)
        {
            case PenaltyStackingRule.Off:
                return false;

            case PenaltyStackingRule.Matching:
                return card.Type == pendingPenaltyType;

            case PenaltyStackingRule.Escalating:
                if (pendingPenaltyType == CardType_UNO.DrawTwo)
                {
                    return card.Type == CardType_UNO.DrawTwo || card.Type == CardType_UNO.Wild_DrawFour;
                }
                return card.Type == CardType_UNO.Wild_DrawFour;

            default:
                return false;
        }
    }

    public static int GetCardPoints(Card card)
    {
        if (card == null) return 0;

        switch (card.Type)
        {
            case CardType_UNO.Number:
                return card.Number < 0 ? 0 : (card.Number > 9 ? 9 : card.Number);
            case CardType_UNO.Skip:
            case CardType_UNO.Reverse:
            case CardType_UNO.DrawTwo:
                return 20;
            case CardType_UNO.Wild_ColorChange:
            case CardType_UNO.Wild_DrawFour:
                return 50;
            default:
                return 0;
        }
    }

    public static int CalculateHandPoints(IEnumerable<Card> hand)
    {
        if (hand == null) return 0;
        return hand.Where(c => c != null).Sum(GetCardPoints);
    }

    public static int CalculateRoundPoints(IPlayer winner, IEnumerable<IPlayer> players)
    {
        if (players == null) return 0;

        int total = 0;
        foreach (var player in players)
        {
            if (player == null || ReferenceEquals(player, winner)) continue;
            total += CalculateHandPoints(player.Hand);
        }
        return total;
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
