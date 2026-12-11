using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public interface IAiStrategy
{
    void ExecuteTurn(AiPlayer aiPlayer);
}

public class ColorMatchStrategy : IAiStrategy
{
    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        var playableCards = aiPlayer.GetPlayableCards()
            .Where(c => !c.IsWild)
            .ToList();

        if (playableCards.Count > 0)
        {
            aiPlayer.PlayCard(playableCards[0]);
        }
        else
        {
            aiPlayer.DrawCard();
        }
    }
}

public class WildCardStrategy : IAiStrategy
{
    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        var validWildCards = aiPlayer.Hand
            .Where(c => c != null && c.IsWild && aiPlayer.CanPlayCard(c))
            .ToList();

        if (validWildCards.Count > 0)
        {
            Card wildCard = validWildCards[0];
            aiPlayer.PlayCard(wildCard);
        }
        else
        {
            aiPlayer.DrawCard();
        }
    }
}

public class CasualPlayStrategy : IAiStrategy
{
    public Card SelectedCard { get; }

    public CasualPlayStrategy() { }

    public CasualPlayStrategy(List<Card> playableCards)
    {
        if (playableCards != null && playableCards.Count > 0)
        {
            SelectedCard = playableCards[Random.Range(0, playableCards.Count)];
        }
    }

    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        if (SelectedCard != null && aiPlayer.Hand.Contains(SelectedCard) && aiPlayer.CanPlayCard(SelectedCard))
        {
            aiPlayer.PlayCard(SelectedCard);
            return;
        }

        var playableCards = aiPlayer.GetPlayableCards();
        if (playableCards.Count > 0)
        {
            aiPlayer.PlayCard(playableCards[Random.Range(0, playableCards.Count)]);
        }
        else
        {
            aiPlayer.DrawCard();
        }
    }
}

public class TacticalPlayStrategy : IAiStrategy
{
    public Card SelectedCard { get; }

    public TacticalPlayStrategy() { }

    public TacticalPlayStrategy(List<Card> playableCards, int nextPlayerCardsLeft, int totalPlayers)
    {
        SelectedCard = SelectTacticalCard(playableCards, nextPlayerCardsLeft, totalPlayers);
    }

    public static Card SelectTacticalCard(List<Card> playableCards, int nextPlayerCardsLeft, int totalPlayers)
    {
        if (playableCards == null || playableCards.Count == 0) return null;

        bool nextPlayerThreat = nextPlayerCardsLeft <= 2;
        if (nextPlayerThreat)
        {
            return playableCards
                .Where(c => c != null)
                .OrderByDescending(c => GetThreatPriority(c, totalPlayers))
                .ThenByDescending(RuleEngine.GetCardPoints)
                .ThenByDescending(c => c.Number)
                .FirstOrDefault();
        }

        return playableCards
            .Where(c => c != null)
            .OrderByDescending(c => c.IsWild ? 0 : 1)
            .ThenByDescending(c => c.Type == CardType_UNO.Wild_ColorChange ? 1 : 0)
            .ThenByDescending(RuleEngine.GetCardPoints)
            .ThenByDescending(c => c.Number)
            .FirstOrDefault();
    }

    private static int GetThreatPriority(Card card, int totalPlayers)
    {
        return card.Type switch
        {
            CardType_UNO.Wild_DrawFour => 600,
            CardType_UNO.DrawTwo => 500,
            CardType_UNO.Skip => 400,
            CardType_UNO.Reverse => totalPlayers <= 2 ? 350 : 300,
            CardType_UNO.Wild_ColorChange => 100,
            _ => 200
        };
    }

    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        if (SelectedCard != null && aiPlayer.Hand.Contains(SelectedCard) && aiPlayer.CanPlayCard(SelectedCard))
        {
            aiPlayer.PlayCard(SelectedCard);
            return;
        }

        var playableCards = aiPlayer.GetPlayableCards();
        if (playableCards.Count == 0)
        {
            aiPlayer.DrawCard();
            return;
        }

        var gm = GameManager.Instance;
        int nextCards = gm != null && gm.GetTurnManager()?.GetNextPlayer() != null
            ? gm.GetTurnManager().GetNextPlayer().CardsLeft
            : int.MaxValue;
        int totalPlayers = gm != null && gm.GetPlayerManager()?.Players != null
            ? gm.GetPlayerManager().Players.Count
            : 2;

        Card chosen = SelectTacticalCard(playableCards, nextCards, totalPlayers);
        if (chosen != null)
        {
            aiPlayer.PlayCard(chosen);
        }
        else
        {
            aiPlayer.DrawCard();
        }
    }
}

public class StackPenaltyStrategy : IAiStrategy
{
    private readonly CardType_UNO penaltyType;
    private readonly PenaltyStackingRule stackingRule;
    private readonly int nextPlayerCardsLeft;
    private readonly bool hasExplicitConfig;

    public StackPenaltyStrategy()
    {
        hasExplicitConfig = false;
    }

    public StackPenaltyStrategy(CardType_UNO penaltyType, PenaltyStackingRule stackingRule, int nextPlayerCardsLeft = int.MaxValue)
    {
        this.penaltyType = penaltyType;
        this.stackingRule = stackingRule;
        this.nextPlayerCardsLeft = nextPlayerCardsLeft;
        hasExplicitConfig = true;
    }

    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        var gm = GameManager.Instance;
        var type = gm != null ? gm.pendingPenaltyType : (hasExplicitConfig ? penaltyType : CardType_UNO.Number);
        var rule = gm != null ? gm.ActiveStackingRule : (hasExplicitConfig ? stackingRule : PenaltyStackingRule.Matching);
        int nextCards = gm != null && gm.GetTurnManager()?.GetNextPlayer() != null
            ? gm.GetTurnManager().GetNextPlayer().CardsLeft
            : nextPlayerCardsLeft;

        var stackCard = aiPlayer.SelectStackCard(type, rule, nextCards);
        if (stackCard != null)
        {
            aiPlayer.PlayCard(stackCard);
        }
        else
        {
            aiPlayer.DrawCard();
        }
    }
}

public class DrawCardStrategy : IAiStrategy
{
    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        aiPlayer.DrawCard();
    }
}
