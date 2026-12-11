using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class PlayerAndAiTests
    {
        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
            typeof(GameManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
        }

        private (GameManager gm, DeckManager deck, UIManager ui) CreateGameHarness()
        {
            var root = new GameObject("TestGameHarness");
            createdObjects.Add(root);

            var gm = root.AddComponent<GameManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
            var deck = root.AddComponent<DeckManager>();
            var ui = root.AddComponent<UIManager>();

            SetPrivateField(gm, "deckManager", deck);
            SetPrivateField(gm, "uiManager", ui);

            return (gm, deck, ui);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing private field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static IAiStrategy InvokeGetBestStrategy(AiPlayer ai)
        {
            var method = typeof(AiPlayer).GetMethod("GetBestStrategy", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing internal method 'GetBestStrategy' on AiPlayer");
            return (IAiStrategy)method.Invoke(ai, null);
        }

        #region PlayerFactory

        [Test]
        public void PlayerFactory_CreatesHumanAndAiPlayers()
        {
            var human = PlayerManager.PlayerFactory.CreatePlayer(PlayerManager.PlayerType.Human, "You");
            var ai = PlayerManager.PlayerFactory.CreatePlayer(PlayerManager.PlayerType.AI, "AI Player 1");

            Assert.IsInstanceOf<HumanPlayer>(human);
            Assert.AreEqual("You", human.Name);

            Assert.IsInstanceOf<AiPlayer>(ai);
            Assert.AreEqual("AI Player 1", ai.Name);
        }

        [Test]
        public void PlayerFactory_InvalidType_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                PlayerManager.PlayerFactory.CreatePlayer((PlayerManager.PlayerType)999, "Invalid"));
        }

        #endregion

        #region PlayerBase Playability & Stacking

        [Test]
        public void PlayerBase_CanPlayCard_AllowsWildDrawFourEvenWhenHoldingPlayableCard()
        {
            var human = new HumanPlayer("You");
            var top = new Card(3, "Red", CardType_UNO.Number);
            var redCard = new Card(7, "Red", CardType_UNO.Number);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            human.AddCard(redCard);
            human.AddCard(wildDrawFour);

            // Under 5B, Wild +4 is playable as a bluff; RuleEngine.IsValidWildDrawFour flags it as illegal.
            Assert.IsTrue(human.CanPlayCard(wildDrawFour, top, "Red"));
            Assert.IsFalse(RuleEngine.IsValidWildDrawFour(human, top, "Red"));
        }

        [Test]
        public void PlayerBase_HasStackableCard_MatchesExactPenaltyType()
        {
            var ai = new AiPlayer("AI Player 1");
            ai.AddCard(new Card(5, "Red", CardType_UNO.Number));
            ai.AddCard(new Card(12, "Blue", CardType_UNO.DrawTwo));

            Assert.IsTrue(ai.HasStackableCard(CardType_UNO.DrawTwo));
            Assert.IsFalse(ai.HasStackableCard(CardType_UNO.Wild_DrawFour));
            Assert.IsFalse(ai.HasStackableCard(CardType_UNO.Number));

            var aiWithWildFour = new AiPlayer("AI Player 2");
            aiWithWildFour.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));

            Assert.IsTrue(aiWithWildFour.HasStackableCard(CardType_UNO.Wild_DrawFour));
            Assert.IsFalse(aiWithWildFour.HasStackableCard(CardType_UNO.DrawTwo));
        }

        #endregion

        #region AiPlayer Strategy & Color Choice

        [Test]
        public void AiPlayer_ChooseMostCommonColor_IgnoresWildAndPicksMostFrequent()
        {
            var ai = new AiPlayer("AI Player 1");
            ai.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            ai.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            ai.AddCard(new Card(2, "Red", CardType_UNO.Number));
            ai.AddCard(new Card(3, "Blue", CardType_UNO.Number));
            ai.AddCard(new Card(6, "Blue", CardType_UNO.Number));
            ai.AddCard(new Card(9, "Blue", CardType_UNO.Number));

            Assert.AreEqual("Blue", ai.ChooseMostCommonColor());
        }

        [Test]
        public void AiPlayer_ChooseMostCommonColor_OnlyWildOrEmptyHand_DefaultsToRed()
        {
            var emptyAi = new AiPlayer("Empty AI");
            Assert.AreEqual("Red", emptyAi.ChooseMostCommonColor());

            var wildOnlyAi = new AiPlayer("Wild AI");
            wildOnlyAi.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            wildOnlyAi.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            Assert.AreEqual("Red", wildOnlyAi.ChooseMostCommonColor());
        }

        [Test]
        public void AiPlayer_GetBestStrategy_SelectsStackColorWildAndDrawAppropriately()
        {
            var (gm, deck, _) = CreateGameHarness();
            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            // 1. No playable cards -> DrawCardStrategy
            var ai = new AiPlayer("AI Player 1");
            ai.AddCard(new Card(2, "Blue", CardType_UNO.Number));
            Assert.IsInstanceOf<DrawCardStrategy>(InvokeGetBestStrategy(ai));

            // 2. Wild card only playable -> WildCardStrategy
            ai.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            Assert.IsInstanceOf<WildCardStrategy>(InvokeGetBestStrategy(ai));

            // 3. Non-wild playable card present -> ColorMatchStrategy
            ai.AddCard(new Card(8, "Red", CardType_UNO.Number));
            Assert.IsInstanceOf<ColorMatchStrategy>(InvokeGetBestStrategy(ai));

            // 4. Pending penalty with matching stack card -> StackPenaltyStrategy
            ai.AddCard(new Card(12, "Green", CardType_UNO.DrawTwo));
            SetPrivateField(gm, "pendingDrawCount", 2);
            gm.pendingPenaltyType = CardType_UNO.DrawTwo;
            Assert.IsInstanceOf<StackPenaltyStrategy>(InvokeGetBestStrategy(ai));

            // 5. Pending Wild +4 penalty with only DrawTwo does NOT stack -> falls back
            gm.pendingPenaltyType = CardType_UNO.Wild_DrawFour;
            Assert.IsInstanceOf<ColorMatchStrategy>(InvokeGetBestStrategy(ai));
        }

        #endregion

        #region HumanPlayer Draw State

        [Test]
        public void HumanPlayer_DrawCardAction_PlayableCard_SetsDrawnStateAndBlocksOtherCards()
        {
            var (gm, deck, ui) = CreateGameHarness();
            var existingUnplayable = new Card(2, "Blue", CardType_UNO.Number);
            var existingPlayable = new Card(9, "Red", CardType_UNO.Number);
            var drawnPlayable = new Card(4, "Red", CardType_UNO.Number);
            var extraDeckCard = new Card(6, "Green", CardType_UNO.Number);
            deck.InitializeDeck(new[] { drawnPlayable, extraDeckCard });
            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            var human = new HumanPlayer("You");
            human.AddCard(existingUnplayable);
            human.AddCard(existingPlayable);
            ui.SetHumanPlayerMadeMove(false);

            human.DrawCardAction();

            Assert.IsTrue(human.HasDrawnThisTurn);
            Assert.AreSame(drawnPlayable, human.DrawnPlayableCard);
            Assert.AreEqual(3, human.CardsLeft);
            Assert.IsFalse(ui.HasHumanPlayerMadeMove());

            // Second draw in the same turn is ignored
            human.DrawCardAction();
            Assert.AreEqual(3, human.CardsLeft);

            // Cannot play another card from hand instead of the drawn playable card
            human.PlaySelectedCard(existingPlayable);
            Assert.AreEqual(3, human.CardsLeft);
            CollectionAssert.Contains(human.Hand, existingPlayable);

            // Playing the drawn playable card succeeds and clears drawn state
            human.PlaySelectedCard(drawnPlayable);
            Assert.IsFalse(human.HasDrawnThisTurn);
            Assert.IsNull(human.DrawnPlayableCard);
            Assert.AreEqual(2, human.CardsLeft);
            Assert.IsTrue(ui.HasHumanPlayerMadeMove());
        }

        [Test]
        public void HumanPlayer_DrawCardAction_UnplayableCard_EndsTurnWithNullDrawnPlayable()
        {
            var (gm, deck, ui) = CreateGameHarness();
            var drawnUnplayable = new Card(9, "Blue", CardType_UNO.Number);
            deck.InitializeDeck(new[] { drawnUnplayable });
            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            var human = new HumanPlayer("You");
            human.AddCard(new Card(1, "Green", CardType_UNO.Number));
            ui.SetHumanPlayerMadeMove(false);

            human.DrawCardAction();

            Assert.IsTrue(human.HasDrawnThisTurn);
            Assert.IsNull(human.DrawnPlayableCard);
            Assert.AreEqual(2, human.CardsLeft);
            Assert.IsTrue(ui.HasHumanPlayerMadeMove());
        }

        [Test]
        public void HumanPlayer_ResetAndClearDrawnState_ResetsFlags()
        {
            var (gm, deck, ui) = CreateGameHarness();
            var drawnPlayable = new Card(4, "Red", CardType_UNO.Number);
            deck.InitializeDeck(new[] { drawnPlayable });
            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            var human = new HumanPlayer("You");
            human.DrawCardAction();
            Assert.IsTrue(human.HasDrawnThisTurn);
            Assert.IsNotNull(human.DrawnPlayableCard);

            human.ClearDrawnCardState();
            Assert.IsFalse(human.HasDrawnThisTurn);
            Assert.IsNull(human.DrawnPlayableCard);

            deck.InitializeDeck(new[] { new Card(6, "Red", CardType_UNO.Number) });
            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            human.DrawCardAction();
            Assert.IsTrue(human.HasDrawnThisTurn);

            human.ResetTurnState();
            Assert.IsFalse(human.HasDrawnThisTurn);
            Assert.IsNull(human.DrawnPlayableCard);
        }

        #endregion
    }
}
