using System.Collections.Generic;
using NUnit.Framework;

namespace UNOCardGame.Tests.EditMode
{
    public class RuleEngineTests
    {
        private class StubPlayer : IPlayer
        {
            public string Name { get; }
            public int CardsLeft => Hand.Count;
            public List<Card> Hand { get; } = new List<Card>();

            public StubPlayer(string name = "TestPlayer")
            {
                Name = name;
            }

            public void TakeTurn() { }
            public void AddCard(Card card) => Hand.Add(card);
            public bool CanPlayCard(Card card) => RuleEngine.CanPlay(card, null, "Red");
            public bool HasStackableCard(CardType_UNO penaltyType) => false;
            public List<Card> GetPlayableCards() => new List<Card>();
        }

        #region CanPlay

        [Test]
        public void CanPlay_NullCandidate_ReturnsFalse()
        {
            var top = new Card(5, "Red", CardType_UNO.Number);
            Assert.IsFalse(RuleEngine.CanPlay(null, top, "Red"));
        }

        [Test]
        public void CanPlay_MatchingColor_ReturnsTrue()
        {
            var top = new Card(5, "Red", CardType_UNO.Number);
            var candidate = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsTrue(RuleEngine.CanPlay(candidate, top, "Red"));
        }

        [Test]
        public void CanPlay_MatchingNumberDifferentColor_ReturnsTrue()
        {
            var top = new Card(7, "Red", CardType_UNO.Number);
            var candidate = new Card(7, "Blue", CardType_UNO.Number);

            Assert.IsTrue(RuleEngine.CanPlay(candidate, top, "Red"));
        }

        [Test]
        public void CanPlay_MatchingActionTypeDifferentColor_ReturnsTrue()
        {
            var top = new Card(10, "Red", CardType_UNO.Skip);
            var candidate = new Card(10, "Green", CardType_UNO.Skip);

            Assert.IsTrue(RuleEngine.CanPlay(candidate, top, "Red"));
        }

        [Test]
        public void CanPlay_WildCard_AlwaysReturnsTrue()
        {
            var top = new Card(4, "Yellow", CardType_UNO.Number);
            var wild = new Card(13, "Wild", CardType_UNO.Wild_ColorChange);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            Assert.IsTrue(RuleEngine.CanPlay(wild, top, "Yellow"));
            Assert.IsTrue(RuleEngine.CanPlay(wildDrawFour, top, "Yellow"));
            Assert.IsTrue(RuleEngine.CanPlay(wildDrawFour, null, string.Empty));
        }

        [Test]
        public void CanPlay_NullTopCard_MatchesCurrentColorOnlyForNonWild()
        {
            var matchingColor = new Card(4, "Blue", CardType_UNO.Number);
            var mismatchedColor = new Card(4, "Red", CardType_UNO.Number);

            Assert.IsTrue(RuleEngine.CanPlay(matchingColor, null, "Blue"));
            Assert.IsFalse(RuleEngine.CanPlay(mismatchedColor, null, "Blue"));
        }

        [Test]
        public void CanPlay_MismatchedColorNumberAndType_ReturnsFalse()
        {
            var top = new Card(3, "Blue", CardType_UNO.Number);
            var candidate = new Card(8, "Green", CardType_UNO.Number);

            Assert.IsFalse(RuleEngine.CanPlay(candidate, top, "Blue"));
        }

        [Test]
        public void Card_IsWild_ReflectsNumber13And14Only()
        {
            Assert.IsFalse(new Card(12, "Red", CardType_UNO.DrawTwo).IsWild);
            Assert.IsTrue(new Card(13, "Wild", CardType_UNO.Wild_ColorChange).IsWild);
            Assert.IsTrue(new Card(14, "Wild", CardType_UNO.Wild_DrawFour).IsWild);
        }

        #endregion

        #region IsValidWildDrawFour

        [Test]
        public void IsValidWildDrawFour_WhenHoldingPlayableColorCard_ReturnsFalse()
        {
            var player = new StubPlayer();
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            player.AddCard(new Card(9, "Red", CardType_UNO.Number));
            var top = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsFalse(RuleEngine.IsValidWildDrawFour(player, top, "Red"));
        }

        [Test]
        public void IsValidWildDrawFour_WhenHoldingPlayableNumberDifferentColor_ReturnsFalse()
        {
            var player = new StubPlayer();
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            player.AddCard(new Card(2, "Blue", CardType_UNO.Number));
            var top = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsFalse(RuleEngine.IsValidWildDrawFour(player, top, "Red"));
        }

        [Test]
        public void IsValidWildDrawFour_WhenHoldingRegularWild_ReturnsFalse()
        {
            var player = new StubPlayer();
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            player.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            var top = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsFalse(RuleEngine.IsValidWildDrawFour(player, top, "Red"));
        }

        [Test]
        public void IsValidWildDrawFour_WhenNoOtherPlayableCard_ReturnsTrue()
        {
            var player = new StubPlayer();
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            player.AddCard(new Card(9, "Blue", CardType_UNO.Number));
            var top = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsTrue(RuleEngine.IsValidWildDrawFour(player, top, "Red"));
        }

        [Test]
        public void IsValidWildDrawFour_WhenHoldingAnotherWildDrawFourOnly_ReturnsTrue()
        {
            var player = new StubPlayer();
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            var top = new Card(2, "Red", CardType_UNO.Number);

            Assert.IsTrue(RuleEngine.IsValidWildDrawFour(player, top, "Red"));
        }

        [Test]
        public void IsValidWildDrawFour_NullPlayer_ReturnsTrue()
        {
            var top = new Card(2, "Red", CardType_UNO.Number);
            Assert.IsTrue(RuleEngine.IsValidWildDrawFour(null, top, "Red"));
        }

        #endregion

        #region CanStackPenalty

        [Test]
        public void CanStackPenalty_DrawTwoOnDrawTwo_ReturnsTrue()
        {
            var drawTwo = new Card(12, "Blue", CardType_UNO.DrawTwo);
            Assert.IsTrue(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.DrawTwo));
        }

        [Test]
        public void CanStackPenalty_WildDrawFourOnWildDrawFour_ReturnsTrue()
        {
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            Assert.IsTrue(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.Wild_DrawFour));
        }

        [Test]
        public void CanStackPenalty_CrossPenaltyTypes_ReturnsFalse()
        {
            var drawTwo = new Card(12, "Red", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            Assert.IsFalse(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.DrawTwo));
            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.Wild_DrawFour));
        }

        [Test]
        public void CanStackPenalty_NonPenaltyCardsOrInvalidPenaltyType_ReturnsFalse()
        {
            var number = new Card(5, "Red", CardType_UNO.Number);
            var skip = new Card(10, "Red", CardType_UNO.Skip);
            var wild = new Card(13, "Wild", CardType_UNO.Wild_ColorChange);
            var drawTwo = new Card(12, "Red", CardType_UNO.DrawTwo);

            Assert.IsFalse(RuleEngine.CanStackPenalty(null, CardType_UNO.DrawTwo));
            Assert.IsFalse(RuleEngine.CanStackPenalty(number, CardType_UNO.DrawTwo));
            Assert.IsFalse(RuleEngine.CanStackPenalty(skip, CardType_UNO.DrawTwo));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wild, CardType_UNO.Wild_DrawFour));
            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.Number));
        }

        #endregion

        #region ResolveWildDrawFourChallenge

        [Test]
        public void ResolveWildDrawFourChallenge_GuiltyBluffer_SingleStack_BlufferDraws4AndChallengerKeepsTurn()
        {
            var outcome = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: false, pendingDrawCount: 4);

            Assert.AreEqual(4, outcome.blufferDrawCount);
            Assert.AreEqual(0, outcome.challengerDrawCount);
            Assert.IsTrue(outcome.challengerKeepsTurn);
        }

        [Test]
        public void ResolveWildDrawFourChallenge_InnocentBluffer_SingleStack_ChallengerDraws6AndLosesTurn()
        {
            var outcome = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: true, pendingDrawCount: 4);

            Assert.AreEqual(0, outcome.blufferDrawCount);
            Assert.AreEqual(6, outcome.challengerDrawCount);
            Assert.IsFalse(outcome.challengerKeepsTurn);
        }

        [Test]
        public void ResolveWildDrawFourChallenge_StackedPenalty_AppliesAccumulatedCount()
        {
            var guiltyStacked = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: false, pendingDrawCount: 8);
            Assert.AreEqual(8, guiltyStacked.blufferDrawCount);
            Assert.AreEqual(0, guiltyStacked.challengerDrawCount);
            Assert.IsTrue(guiltyStacked.challengerKeepsTurn);

            var innocentStacked = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: true, pendingDrawCount: 12);
            Assert.AreEqual(0, innocentStacked.blufferDrawCount);
            Assert.AreEqual(14, innocentStacked.challengerDrawCount);
            Assert.IsFalse(innocentStacked.challengerKeepsTurn);
        }

        [Test]
        public void ResolveWildDrawFourChallenge_ZeroPendingCount_DefaultsToFour()
        {
            var guilty = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: false, pendingDrawCount: 0);
            Assert.AreEqual(4, guilty.blufferDrawCount);
            Assert.IsTrue(guilty.challengerKeepsTurn);

            var innocent = RuleEngine.ResolveWildDrawFourChallenge(wasLegal: true, pendingDrawCount: 0);
            Assert.AreEqual(6, innocent.challengerDrawCount);
            Assert.IsFalse(innocent.challengerKeepsTurn);
        }

        #endregion
    }
}
