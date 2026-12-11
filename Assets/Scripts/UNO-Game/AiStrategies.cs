using System.Linq;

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

public class StackPenaltyStrategy : IAiStrategy
{
    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        var type = GameManager.Instance != null ? GameManager.Instance.pendingPenaltyType : CardType_UNO.Number;
        var stackCard = aiPlayer.Hand.FirstOrDefault(c => RuleEngine.CanStackPenalty(c, type));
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
