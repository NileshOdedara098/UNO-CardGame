using System.Linq;

public interface IAiStrategy
{
    void ExecuteTurn(AiPlayer aiPlayer);
}

public class ColorMatchStrategy : IAiStrategy
{
    public void ExecuteTurn(AiPlayer aiPlayer)
    {
        Card topDiscard = GameManager.Instance.GetDeckManager().TopDiscardCard;
        var playableCards = aiPlayer.GetPlayableCards(topDiscard)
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
        Card wildCard = aiPlayer.Hand.FirstOrDefault(c => c.IsWild);
        if (wildCard != null)
        {
            GameManager.Instance.ChangeColor(aiPlayer.ChooseMostCommonColor());            
            aiPlayer.PlayCard(wildCard);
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