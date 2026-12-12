using UnityEngine;
using System.Collections;
using System.Linq;
using System;

public class AiPlayer : PlayerBase
{
    private static readonly string[] WildColors = { "Red", "Green", "Blue", "Yellow" };

    internal IAiStrategy currentStrategy;
    public bool HasCompletedTurn { get; private set; }
    public AiDifficulty Difficulty { get; set; } = AiDifficulty.Standard;

    public AiPlayer(string playerName) : this(playerName, AiDifficulty.Standard) { }

    public AiPlayer(string playerName, AiDifficulty difficulty) : base(playerName)
    {
        Difficulty = difficulty;
    }

    public override void TakeTurn()
    {
        HasCompletedTurn = false;
        currentStrategy = GetBestStrategy();

        if (GameManager.Instance == null)
        {
            currentStrategy?.ExecuteTurn(this);
            HasCompletedTurn = true;
            return;
        }

        Action executeAction = () =>
        {
            if (GameManager.Instance != null && GameManager.Instance.IsMatchActive)
            {
                currentStrategy?.ExecuteTurn(this);
            }
            HasCompletedTurn = true;
        };

        GameManager.Instance.StartCoroutine(DelayedExecution(1.0f, executeAction));
    }

    private IEnumerator DelayedExecution(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
    }

    internal IAiStrategy GetBestStrategy()
    {
        var gm = GameManager.Instance;
        Card topDiscard = gm != null ? gm.TopDiscardCard : null;
        string currentColor = gm != null ? gm.CurrentColor : string.Empty;
        CardType_UNO pendingPenaltyType = (gm != null && gm.PendingDrawCount > 0)
            ? gm.pendingPenaltyType
            : CardType_UNO.Number;
        PenaltyStackingRule stackingRule = gm != null ? gm.ActiveStackingRule : PenaltyStackingRule.Matching;
        int nextPlayerCardsLeft = gm != null && gm.GetTurnManager()?.GetNextPlayer() != null
            ? gm.GetTurnManager().GetNextPlayer().CardsLeft
            : int.MaxValue;
        int totalPlayers = gm != null && gm.GetPlayerManager()?.Players != null
            ? gm.GetPlayerManager().Players.Count
            : 2;

        return GetBestStrategy(topDiscard, currentColor, pendingPenaltyType, stackingRule, nextPlayerCardsLeft, totalPlayers);
    }

    public IAiStrategy GetBestStrategy(
        Card topDiscard,
        string currentColor,
        CardType_UNO pendingPenaltyType,
        PenaltyStackingRule stackingRule,
        int nextPlayerCardsLeft,
        int totalPlayers)
    {
        bool hasPendingPenalty = pendingPenaltyType == CardType_UNO.DrawTwo ||
                                 pendingPenaltyType == CardType_UNO.Wild_DrawFour;

        if (hasPendingPenalty && HasStackableCard(pendingPenaltyType, stackingRule))
        {
            if (Difficulty != AiDifficulty.Casual || UnityEngine.Random.value < 0.5f)
            {
                return new StackPenaltyStrategy(pendingPenaltyType, stackingRule, nextPlayerCardsLeft);
            }
        }

        var playableCards = GetPlayableCards(topDiscard, currentColor);
        if (playableCards.Count == 0)
            return new DrawCardStrategy();

        switch (Difficulty)
        {
            case AiDifficulty.Casual:
                return new CasualPlayStrategy(playableCards);

            case AiDifficulty.Tactical:
                return new TacticalPlayStrategy(playableCards, nextPlayerCardsLeft, totalPlayers);

            case AiDifficulty.Standard:
            default:
                if (playableCards.Any(c => !c.IsWild))
                    return new ColorMatchStrategy();
                return new WildCardStrategy();
        }
    }

    public Card SelectStackCard(CardType_UNO pendingPenaltyType, PenaltyStackingRule stackingRule, int nextPlayerCardsLeft = int.MaxValue)
    {
        var stackable = Hand
            .Where(c => RuleEngine.CanStackPenalty(c, pendingPenaltyType, stackingRule))
            .ToList();

        if (stackable.Count == 0) return null;

        if (Difficulty == AiDifficulty.Casual)
        {
            return stackable[UnityEngine.Random.Range(0, stackable.Count)];
        }

        if (Difficulty == AiDifficulty.Tactical)
        {
            if (nextPlayerCardsLeft <= 2)
            {
                return stackable
                    .OrderByDescending(c => c.Type == CardType_UNO.Wild_DrawFour ? 1 : 0)
                    .First();
            }

            return stackable
                .OrderBy(c => c.Type == CardType_UNO.Wild_DrawFour ? 1 : 0)
                .First();
        }

        return stackable[0];
    }

    public Card ChooseStackCardForPenalty(CardType_UNO pendingPenaltyType, PenaltyStackingRule stackingRule, int nextPlayerCardsLeft = int.MaxValue)
    {
        if (!HasStackableCard(pendingPenaltyType, stackingRule)) return null;

        if (Difficulty == AiDifficulty.Casual && UnityEngine.Random.value >= 0.5f)
        {
            return null;
        }

        return SelectStackCard(pendingPenaltyType, stackingRule, nextPlayerCardsLeft);
    }

    public string ChooseMostCommonColor()
    {
        return SelectPreferredHandColor(preferHighPointAndAvoidActive: false);
    }

    public string ChooseWildColor()
    {
        switch (Difficulty)
        {
            case AiDifficulty.Casual:
                return WildColors[UnityEngine.Random.Range(0, WildColors.Length)];

            case AiDifficulty.Tactical:
                return SelectPreferredHandColor(preferHighPointAndAvoidActive: true);

            case AiDifficulty.Standard:
            default:
                return ChooseMostCommonColor();
        }
    }

    private string SelectPreferredHandColor(bool preferHighPointAndAvoidActive)
    {
        var groups = Hand
            .Where(c => c != null && !c.IsWild && !string.IsNullOrEmpty(c.Color))
            .GroupBy(c => c.Color)
            .OrderByDescending(g => g.Count());

        if (!preferHighPointAndAvoidActive)
        {
            return groups.FirstOrDefault()?.Key ?? "Red";
        }

        string activeColor = GameManager.Instance != null ? GameManager.Instance.CurrentColor : string.Empty;
        return groups
            .ThenByDescending(g => g.Sum(RuleEngine.GetCardPoints))
            .ThenBy(g => string.Equals(g.Key, activeColor, StringComparison.Ordinal) ? 1 : 0)
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .FirstOrDefault()?.Key ?? "Red";
    }

    public float GetWildDrawFourChallengeProbability(int blufferCardsLeft)
    {
        return Difficulty switch
        {
            AiDifficulty.Casual => 0.15f,
            AiDifficulty.Tactical => blufferCardsLeft <= 2 ? 0.65f : (blufferCardsLeft >= 5 ? 0.20f : 0.40f),
            _ => blufferCardsLeft <= 2 ? 0.50f : 0.30f
        };
    }

    public bool ShouldChallengeWildDrawFour(IPlayer bluffer)
    {
        int blufferCards = bluffer != null ? bluffer.CardsLeft : int.MaxValue;
        return UnityEngine.Random.value < GetWildDrawFourChallengeProbability(blufferCards);
    }

    public void PlayCard(Card card)
    {
        if (card == null) return;

        PenaltyStackingRule stackingRule = GameManager.Instance != null
            ? GameManager.Instance.ActiveStackingRule
            : PenaltyStackingRule.Matching;

        bool isStackPlay = GameManager.Instance != null &&
                           GameManager.Instance.PendingDrawCount > 0 &&
                           RuleEngine.CanStackPenalty(card, GameManager.Instance.pendingPenaltyType, stackingRule);

        if (!isStackPlay && !CanPlayCard(card))
        {
            Debug.LogWarning($"{Name} tried to play invalid card: {card.Color} {card.Number}");
            DrawCard();
            return;
        }

        if (base.PlayCard(card))
        {
            if (GameManager.Instance == null) return;

            string chosenColor = card.IsWild ? ChooseWildColor() : card.Color;
            GameManager.Instance.ProcessPlayedCard(this, card, chosenColor);
        }
    }

    public void DrawCard()
    {
        if (GameManager.Instance == null) return;

        var deck = GameManager.Instance.GetDeckManager();
        var ui = GameManager.Instance.GetUIManager();
        if (deck == null) return;

        Card drawnCard = deck.DrawCard();
        if (drawnCard != null)
        {
            AddCard(drawnCard);
            if (CardsLeft >= 2)
            {
                GameManager.Instance.ResetUnoStatus(this);
            }
            GameManager.Instance.PlayDrawSfx();
            ui?.DisplayDialogue($"{Name} drew a card");

            if (CanPlayCard(drawnCard))
            {
                PlayCard(drawnCard);
            }
        }
        else
        {
            ui?.DisplayDialogue($"{Name} has no cards to draw.");
        }
    }
}
