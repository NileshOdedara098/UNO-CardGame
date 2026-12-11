using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class Sprint3GameplayTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private GameManager activeGameManager;

        [TearDown]
        public void TearDown()
        {
            if (activeGameManager != null)
            {
                activeGameManager.StopGame();
                activeGameManager = null;
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            Time.timeScale = 1f;
            typeof(GameManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
        }

        private (GameManager gm, DeckManager deck, PlayerManager pm, TurnManager tm, UIManager ui) CreateFullGameHarness(int deckCardCount = 60)
        {
            var root = new GameObject("Sprint3TestGameHarness");
            createdObjects.Add(root);

            var gm = root.AddComponent<GameManager>();
            activeGameManager = gm;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);

            var deck = root.AddComponent<DeckManager>();
            var pm = root.AddComponent<PlayerManager>();
            var tm = root.AddComponent<TurnManager>();
            var ui = root.AddComponent<UIManager>();

            var db = ScriptableObject.CreateInstance<CardDatabase>();
            createdObjects.Add(db);
            db.cardData = new List<CardData_UNO>();

            string[] colors = { "Red", "Green", "Blue", "Yellow" };
            for (int i = 0; i < deckCardCount; i++)
            {
                var data = ScriptableObject.CreateInstance<CardData_UNO>();
                createdObjects.Add(data);
                data.number = i % 10;
                data.color = colors[i % colors.Length];
                db.cardData.Add(data);
            }

            SetPrivateField(gm, "uiManager", ui);
            SetPrivateField(gm, "deckManager", deck);
            SetPrivateField(gm, "playerManager", pm);
            SetPrivateField(gm, "turnManager", tm);
            SetPrivateField(gm, "cardDatabase", db);

            return (gm, deck, pm, tm, ui);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing private field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void InvokeHandlePlayerVictory(GameManager gm, IPlayer winner)
        {
            var method = typeof(GameManager).GetMethod("HandlePlayerVictory", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Missing private method 'HandlePlayerVictory' on GameManager");
            method.Invoke(gm, new object[] { winner });
        }

        private TMP_Text CreateTmpText(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            createdObjects.Add(go);
            return go.GetComponent<TextMeshProUGUI>();
        }

        #region PenaltyStackingRule

        [Test]
        public void CanStackPenalty_OffRule_RejectsAllPenaltyCards()
        {
            var drawTwo = new Card(12, "Red", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.DrawTwo, PenaltyStackingRule.Off));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.DrawTwo, PenaltyStackingRule.Off));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Off));
            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Off));
        }

        [Test]
        public void CanStackPenalty_MatchingRule_AllowsSameTypeOnly()
        {
            var drawTwo = new Card(12, "Blue", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            Assert.IsTrue(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.DrawTwo, PenaltyStackingRule.Matching));
            Assert.IsTrue(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Matching));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.DrawTwo, PenaltyStackingRule.Matching));
            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Matching));
        }

        [Test]
        public void CanStackPenalty_EscalatingRule_AllowsWildDrawFourOnDrawTwo_RejectsDrawTwoOnWildDrawFour()
        {
            var drawTwo = new Card(12, "Green", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            var skip = new Card(10, "Green", CardType_UNO.Skip);
            var wild = new Card(13, "Wild", CardType_UNO.Wild_ColorChange);

            Assert.IsTrue(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating));
            Assert.IsTrue(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating));
            Assert.IsTrue(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Escalating));
            Assert.IsFalse(RuleEngine.CanStackPenalty(drawTwo, CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Escalating));

            Assert.IsFalse(RuleEngine.CanStackPenalty(skip, CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wild, CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating));
            Assert.IsFalse(RuleEngine.CanStackPenalty(wildDrawFour, CardType_UNO.Number, PenaltyStackingRule.Escalating));
        }

        [Test]
        public void PlayerBase_HasStackableCard_RespectsPenaltyStackingRuleOverload()
        {
            var player = new HumanPlayer("You");
            player.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));

            Assert.IsFalse(player.HasStackableCard(CardType_UNO.DrawTwo, PenaltyStackingRule.Off));
            Assert.IsFalse(player.HasStackableCard(CardType_UNO.DrawTwo, PenaltyStackingRule.Matching));
            Assert.IsTrue(player.HasStackableCard(CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating));
            Assert.IsTrue(player.HasStackableCard(CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Matching));
            Assert.IsFalse(player.HasStackableCard(CardType_UNO.Wild_DrawFour, PenaltyStackingRule.Off));
        }

        [Test]
        public void GameManager_EscalatingStack_WildDrawFourOnDrawTwo_UpdatesPenaltyAndChallengeTracking()
        {
            var (gm, deck, pm, _, _) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Escalating, MatchMode.QuickMatch, AiDifficulty.Standard);

            var human = pm.Players[0];
            var ai = pm.Players[1];
            human.Hand.Clear();
            ai.Hand.Clear();

            var redDrawTwo = new Card(12, "Red", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            var aiRedNine = new Card(9, "Red", CardType_UNO.Number);
            var aiBlueOne = new Card(1, "Blue", CardType_UNO.Number);
            human.AddCard(redDrawTwo);
            human.AddCard(new Card(3, "Yellow", CardType_UNO.Number));
            ai.AddCard(wildDrawFour);
            ai.AddCard(aiRedNine);
            ai.AddCard(aiBlueOne);

            deck.DiscardCard(new Card(5, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            // Step 1: Human plays +2
            gm.ProcessPlayedCard(human, redDrawTwo, "Red");
            Assert.AreEqual(2, gm.PendingDrawCount);
            Assert.AreEqual(CardType_UNO.DrawTwo, gm.pendingPenaltyType);

            // Step 2: AI escalates with +4 while holding a Red 9 (illegal bluff)
            ai.Hand.Remove(wildDrawFour);
            gm.ProcessPlayedCard(ai, wildDrawFour, "Blue");

            Assert.AreEqual(6, gm.PendingDrawCount);
            Assert.AreEqual(CardType_UNO.Wild_DrawFour, gm.pendingPenaltyType);
            Assert.AreEqual("Blue", gm.CurrentColor);
            Assert.AreSame(ai, gm.LastWildDrawFourPlayer);
            Assert.IsFalse(gm.LastWildDrawFourWasLegal);
        }

        #endregion

        #region Card & Round Point Calculation

        [Test]
        public void RuleEngine_GetCardPoints_MatchesOfficialUnoValues()
        {
            Assert.AreEqual(0, RuleEngine.GetCardPoints(null));
            Assert.AreEqual(0, RuleEngine.GetCardPoints(new Card(-1, "Red", CardType_UNO.Number)));
            Assert.AreEqual(0, RuleEngine.GetCardPoints(new Card(0, "Red", CardType_UNO.Number)));
            Assert.AreEqual(7, RuleEngine.GetCardPoints(new Card(7, "Blue", CardType_UNO.Number)));
            Assert.AreEqual(9, RuleEngine.GetCardPoints(new Card(9, "Green", CardType_UNO.Number)));

            Assert.AreEqual(20, RuleEngine.GetCardPoints(new Card(10, "Red", CardType_UNO.Skip)));
            Assert.AreEqual(20, RuleEngine.GetCardPoints(new Card(11, "Yellow", CardType_UNO.Reverse)));
            Assert.AreEqual(20, RuleEngine.GetCardPoints(new Card(12, "Blue", CardType_UNO.DrawTwo)));

            Assert.AreEqual(50, RuleEngine.GetCardPoints(new Card(13, "Wild", CardType_UNO.Wild_ColorChange)));
            Assert.AreEqual(50, RuleEngine.GetCardPoints(new Card(14, "Wild", CardType_UNO.Wild_DrawFour)));
        }

        [Test]
        public void RuleEngine_CalculateHandPoints_SumsNonNullCards()
        {
            Assert.AreEqual(0, RuleEngine.CalculateHandPoints(null));
            Assert.AreEqual(0, RuleEngine.CalculateHandPoints(new List<Card>()));

            var hand = new List<Card>
            {
                new Card(0, "Red", CardType_UNO.Number),
                new Card(8, "Blue", CardType_UNO.Number),
                null,
                new Card(10, "Green", CardType_UNO.Skip),
                new Card(12, "Yellow", CardType_UNO.DrawTwo),
                new Card(13, "Wild", CardType_UNO.Wild_ColorChange),
                new Card(14, "Wild", CardType_UNO.Wild_DrawFour)
            };

            // 0 + 8 + 20 + 20 + 50 + 50 = 148
            Assert.AreEqual(148, RuleEngine.CalculateHandPoints(hand));
        }

        [Test]
        public void RuleEngine_CalculateRoundPoints_SumsOpponentsAndExcludesWinner()
        {
            Assert.AreEqual(0, RuleEngine.CalculateRoundPoints(new HumanPlayer("You"), null));

            var winner = new HumanPlayer("You");
            winner.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour)); // Ignored even if winner somehow held a card

            var ai1 = new AiPlayer("AI Player 1");
            ai1.AddCard(new Card(5, "Red", CardType_UNO.Number));   // 5
            ai1.AddCard(new Card(11, "Red", CardType_UNO.Reverse)); // 20

            var ai2 = new AiPlayer("AI Player 2");
            ai2.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange)); // 50
            ai2.AddCard(new Card(9, "Yellow", CardType_UNO.Number));          // 9

            int total = RuleEngine.CalculateRoundPoints(winner, new IPlayer[] { winner, null, ai1, ai2 });
            Assert.AreEqual(84, total);
        }

        #endregion

        #region SortHand

        [Test]
        public void PlayerBase_SortHand_SortsDeterministicallyByColorThenNumber()
        {
            var human = new HumanPlayer("You");
            human.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            human.AddCard(new Card(9, "Yellow", CardType_UNO.Number));
            human.AddCard(new Card(12, "Red", CardType_UNO.DrawTwo));
            human.AddCard(new Card(3, "Blue", CardType_UNO.Number));
            human.AddCard(new Card(10, "Green", CardType_UNO.Skip));
            human.AddCard(new Card(1, "Red", CardType_UNO.Number));
            human.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            human.AddCard(new Card(2, "Green", CardType_UNO.Number));
            human.AddCard(new Card(11, "Blue", CardType_UNO.Reverse));
            human.AddCard(new Card(0, "Yellow", CardType_UNO.Number));

            human.SortHand();

            Assert.AreEqual(10, human.Hand.Count);
            Assert.AreEqual(("Red", 1), (human.Hand[0].Color, human.Hand[0].Number));
            Assert.AreEqual(("Red", 12), (human.Hand[1].Color, human.Hand[1].Number));
            Assert.AreEqual(("Green", 2), (human.Hand[2].Color, human.Hand[2].Number));
            Assert.AreEqual(("Green", 10), (human.Hand[3].Color, human.Hand[3].Number));
            Assert.AreEqual(("Blue", 3), (human.Hand[4].Color, human.Hand[4].Number));
            Assert.AreEqual(("Blue", 11), (human.Hand[5].Color, human.Hand[5].Number));
            Assert.AreEqual(("Yellow", 0), (human.Hand[6].Color, human.Hand[6].Number));
            Assert.AreEqual(("Yellow", 9), (human.Hand[7].Color, human.Hand[7].Number));
            Assert.AreEqual(("Wild", 13), (human.Hand[8].Color, human.Hand[8].Number));
            Assert.AreEqual(("Wild", 14), (human.Hand[9].Color, human.Hand[9].Number));
        }

        [Test]
        public void PlayerBase_SortHand_EmptyOrSingleCard_DoesNotThrow()
        {
            var human = new HumanPlayer("You");
            Assert.DoesNotThrow(() => human.SortHand());
            Assert.AreEqual(0, human.Hand.Count);

            var onlyCard = new Card(4, "Blue", CardType_UNO.Number);
            human.AddCard(onlyCard);
            Assert.DoesNotThrow(() => human.SortHand());
            Assert.AreSame(onlyCard, human.Hand[0]);
        }

        [Test]
        public void UIManager_OnSortHandClicked_SortsDuringActiveMatch_AndRespectsGuards()
        {
            var (gm, _, pm, _, ui) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Matching, MatchMode.QuickMatch, AiDifficulty.Standard);

            var human = (HumanPlayer)pm.Players[0];
            human.Hand.Clear();
            human.AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));
            human.AddCard(new Card(5, "Red", CardType_UNO.Number));

            // Paused -> ignored
            Time.timeScale = 0f;
            ui.OnSortHandClicked();
            Assert.AreEqual("Wild", human.Hand[0].Color);

            // WildColorChooser open -> ignored
            Time.timeScale = 1f;
            var chooser = new GameObject("WildChooser");
            createdObjects.Add(chooser);
            chooser.SetActive(true);
            SetPrivateField(ui, "wildColorChooserPanel", chooser);
            ui.OnSortHandClicked();
            Assert.AreEqual("Wild", human.Hand[0].Color);

            // Active unpaused match -> sorts hand
            chooser.SetActive(false);
            ui.OnSortHandClicked();
            Assert.AreEqual("Red", human.Hand[0].Color);
            Assert.AreEqual("Wild", human.Hand[1].Color);
        }

        #endregion

        #region AiDifficulty & Strategies

        [Test]
        public void PlayerManager_InitializePlayers_AssignsConfiguredDifficultyToAllAiPlayers()
        {
            var (_, _, pm, _, _) = CreateFullGameHarness();
            pm.InitializePlayers(3, AiDifficulty.Tactical);

            Assert.AreEqual(4, pm.Players.Count);
            Assert.IsInstanceOf<HumanPlayer>(pm.Players[0]);
            for (int i = 1; i < pm.Players.Count; i++)
            {
                var ai = pm.Players[i] as AiPlayer;
                Assert.IsNotNull(ai);
                Assert.AreEqual(AiDifficulty.Tactical, ai.Difficulty);
            }
        }

        [Test]
        public void AiPlayer_GetBestStrategy_RoutesByDifficulty()
        {
            var top = new Card(4, "Red", CardType_UNO.Number);

            var casualAi = new AiPlayer("Casual AI", AiDifficulty.Casual);
            casualAi.AddCard(new Card(7, "Red", CardType_UNO.Number));
            casualAi.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            Assert.IsInstanceOf<CasualPlayStrategy>(
                casualAi.GetBestStrategy(top, "Red", CardType_UNO.Number, PenaltyStackingRule.Matching, 5, 3));

            var standardAi = new AiPlayer("Standard AI", AiDifficulty.Standard);
            standardAi.AddCard(new Card(7, "Red", CardType_UNO.Number));
            standardAi.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            Assert.IsInstanceOf<ColorMatchStrategy>(
                standardAi.GetBestStrategy(top, "Red", CardType_UNO.Number, PenaltyStackingRule.Matching, 5, 3));

            var tacticalAi = new AiPlayer("Tactical AI", AiDifficulty.Tactical);
            tacticalAi.AddCard(new Card(7, "Red", CardType_UNO.Number));
            tacticalAi.AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange));
            Assert.IsInstanceOf<TacticalPlayStrategy>(
                tacticalAi.GetBestStrategy(top, "Red", CardType_UNO.Number, PenaltyStackingRule.Matching, 5, 3));

            // No playable cards -> DrawCardStrategy regardless of difficulty
            var noPlayAi = new AiPlayer("Empty Tactical", AiDifficulty.Tactical);
            noPlayAi.AddCard(new Card(2, "Blue", CardType_UNO.Number));
            Assert.IsInstanceOf<DrawCardStrategy>(
                noPlayAi.GetBestStrategy(top, "Red", CardType_UNO.Number, PenaltyStackingRule.Matching, 1, 3));
        }

        [Test]
        public void TacticalPlayStrategy_WhenNextPlayerIsThreat_PrioritizesDisruptionOrder()
        {
            var wildColor = new Card(13, "Wild", CardType_UNO.Wild_ColorChange);
            var numberNine = new Card(9, "Red", CardType_UNO.Number);
            var reverse = new Card(11, "Red", CardType_UNO.Reverse);
            var skip = new Card(10, "Red", CardType_UNO.Skip);
            var drawTwo = new Card(12, "Red", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);

            // Wild_DrawFour beats all
            Assert.AreSame(wildDrawFour, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildColor, numberNine, reverse, skip, drawTwo, wildDrawFour },
                nextPlayerCardsLeft: 2, totalPlayers: 4));

            // DrawTwo beats Skip, Reverse, Number, Wild_ColorChange
            Assert.AreSame(drawTwo, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildColor, numberNine, reverse, skip, drawTwo },
                nextPlayerCardsLeft: 1, totalPlayers: 4));

            // Skip beats Reverse, Number, Wild_ColorChange
            Assert.AreSame(skip, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildColor, numberNine, reverse, skip },
                nextPlayerCardsLeft: 2, totalPlayers: 4));

            // Reverse beats Number and Wild_ColorChange
            Assert.AreSame(reverse, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildColor, numberNine, reverse },
                nextPlayerCardsLeft: 2, totalPlayers: 4));

            // Number beats Wild_ColorChange when no attacks remain
            Assert.AreSame(numberNine, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildColor, numberNine },
                nextPlayerCardsLeft: 2, totalPlayers: 2));
        }

        [Test]
        public void TacticalPlayStrategy_WhenNextPlayerNotThreat_SavesWildsAndShedsHighPoints()
        {
            var wildColor = new Card(13, "Wild", CardType_UNO.Wild_ColorChange);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            var lowNumber = new Card(2, "Red", CardType_UNO.Number);
            var highNumber = new Card(9, "Red", CardType_UNO.Number);
            var skip = new Card(10, "Red", CardType_UNO.Skip);

            // Sheds 20-pt action before 9-pt number, saves Wilds
            Assert.AreSame(skip, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildDrawFour, wildColor, lowNumber, highNumber, skip },
                nextPlayerCardsLeft: 5, totalPlayers: 4));

            // Sheds high number before low number, saves Wilds
            Assert.AreSame(highNumber, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildDrawFour, wildColor, lowNumber, highNumber },
                nextPlayerCardsLeft: 4, totalPlayers: 4));

            // When only Wilds playable, plays Wild_ColorChange before saving Wild_DrawFour
            Assert.AreSame(wildColor, TacticalPlayStrategy.SelectTacticalCard(
                new List<Card> { wildDrawFour, wildColor },
                nextPlayerCardsLeft: 5, totalPlayers: 4));
        }

        [Test]
        public void AiPlayer_TacticalSelectStackCard_PrefersWildDrawFourOnThreatAndDrawTwoOtherwise()
        {
            var tactical = new AiPlayer("Tactical", AiDifficulty.Tactical);
            var drawTwo = new Card(12, "Blue", CardType_UNO.DrawTwo);
            var wildDrawFour = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            tactical.AddCard(drawTwo);
            tactical.AddCard(wildDrawFour);

            Assert.AreSame(wildDrawFour, tactical.SelectStackCard(CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating, nextPlayerCardsLeft: 2));
            Assert.AreSame(drawTwo, tactical.SelectStackCard(CardType_UNO.DrawTwo, PenaltyStackingRule.Escalating, nextPlayerCardsLeft: 5));
        }

        [Test]
        public void AiPlayer_ChooseWildColor_DiffersAppropriatelyAcrossDifficulties()
        {
            var (gm, _, _, _, _) = CreateFullGameHarness();
            gm.SetWildColor("Blue");

            // Tactical breaks 2-vs-2 count tie toward higher point sum (Green: 20+9=29 vs Blue: 1+2=3)
            var tactical = new AiPlayer("Tactical", AiDifficulty.Tactical);
            tactical.AddCard(new Card(1, "Blue", CardType_UNO.Number));
            tactical.AddCard(new Card(2, "Blue", CardType_UNO.Number));
            tactical.AddCard(new Card(10, "Green", CardType_UNO.Skip));
            tactical.AddCard(new Card(9, "Green", CardType_UNO.Number));
            Assert.AreEqual("Green", tactical.ChooseWildColor());

            // Tactical breaks equal count AND equal points tie by avoiding activeColor ("Blue")
            var tieBreakTactical = new AiPlayer("TieBreak", AiDifficulty.Tactical);
            tieBreakTactical.AddCard(new Card(5, "Blue", CardType_UNO.Number));
            tieBreakTactical.AddCard(new Card(5, "Yellow", CardType_UNO.Number));
            Assert.AreEqual("Yellow", tieBreakTactical.ChooseWildColor());

            // Standard picks most common color
            var standard = new AiPlayer("Standard", AiDifficulty.Standard);
            standard.AddCard(new Card(4, "Red", CardType_UNO.Number));
            standard.AddCard(new Card(6, "Yellow", CardType_UNO.Number));
            standard.AddCard(new Card(7, "Yellow", CardType_UNO.Number));
            Assert.AreEqual("Yellow", standard.ChooseWildColor());

            // Casual always picks one of the four valid colors
            var casual = new AiPlayer("Casual", AiDifficulty.Casual);
            string chosen = casual.ChooseWildColor();
            CollectionAssert.Contains(new[] { "Red", "Green", "Blue", "Yellow" }, chosen);
        }

        [Test]
        public void AiPlayer_ChallengeProbabilities_MatchDifficultyTiers()
        {
            var casual = new AiPlayer("Casual", AiDifficulty.Casual);
            Assert.AreEqual(0.15f, casual.GetWildDrawFourChallengeProbability(1), 0.001f);
            Assert.AreEqual(0.15f, casual.GetWildDrawFourChallengeProbability(6), 0.001f);

            var standard = new AiPlayer("Standard", AiDifficulty.Standard);
            Assert.AreEqual(0.50f, standard.GetWildDrawFourChallengeProbability(2), 0.001f);
            Assert.AreEqual(0.30f, standard.GetWildDrawFourChallengeProbability(5), 0.001f);

            var tactical = new AiPlayer("Tactical", AiDifficulty.Tactical);
            Assert.AreEqual(0.65f, tactical.GetWildDrawFourChallengeProbability(2), 0.001f);
            Assert.AreEqual(0.40f, tactical.GetWildDrawFourChallengeProbability(4), 0.001f);
            Assert.AreEqual(0.20f, tactical.GetWildDrawFourChallengeProbability(5), 0.001f);
        }

        [Test]
        public void CasualAndTacticalStrategies_ExecuteTurn_PlayExpectedCardOrDraw()
        {
            var (gm, deck, pm, tm, _) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Matching, MatchMode.QuickMatch, AiDifficulty.Tactical);

            var ai = (AiPlayer)pm.Players[1];
            var human = (HumanPlayer)pm.Players[0];
            human.Hand.Clear();
            human.AddCard(new Card(5, "Green", CardType_UNO.Number)); // 1 card left -> threat

            ai.Hand.Clear();
            var lowRed = new Card(1, "Red", CardType_UNO.Number);
            var redSkip = new Card(10, "Red", CardType_UNO.Skip);
            ai.AddCard(lowRed);
            ai.AddCard(redSkip);

            deck.DiscardCard(new Card(4, "Red", CardType_UNO.Number));
            gm.SetWildColor("Red");

            // Ensure next player from AI is Human (1 card left)
            tm.NextTurn();
            Assert.AreSame(ai, tm.GetCurrentPlayer());
            Assert.AreSame(human, tm.GetNextPlayer());

            var tacticalStrategy = ai.GetBestStrategy(gm.TopDiscardCard, gm.CurrentColor, CardType_UNO.Number, gm.ActiveStackingRule, human.CardsLeft, pm.Players.Count);
            Assert.IsInstanceOf<TacticalPlayStrategy>(tacticalStrategy);
            tacticalStrategy.ExecuteTurn(ai);

            // Tactical AI played the Skip (threat disruption) onto discard pile
            Assert.AreSame(redSkip, deck.TopDiscardCard);
            Assert.AreEqual(1, ai.CardsLeft);

            // CasualPlayStrategy plays one of the playable cards from hand
            var casualAi = new AiPlayer("Casual", AiDifficulty.Casual);
            var playableA = new Card(2, "Red", CardType_UNO.Number);
            var playableB = new Card(8, "Red", CardType_UNO.Number);
            casualAi.AddCard(playableA);
            casualAi.AddCard(playableB);
            casualAi.AddCard(new Card(3, "Blue", CardType_UNO.Number));

            var casualStrategy = new CasualPlayStrategy(casualAi.GetPlayableCards(deck.TopDiscardCard, "Red"));
            casualStrategy.ExecuteTurn(casualAi);
            Assert.AreEqual(2, casualAi.CardsLeft);
            Assert.IsTrue(ReferenceEquals(deck.TopDiscardCard, playableA) || ReferenceEquals(deck.TopDiscardCard, playableB));

            // TacticalPlayStrategy draws when no playable cards remain
            var emptyTactical = new AiPlayer("EmptyTactical", AiDifficulty.Tactical);
            emptyTactical.AddCard(new Card(7, "Yellow", CardType_UNO.Number));
            int deckBefore = deck.Deck.Count;
            new TacticalPlayStrategy(new List<Card>(), 5, 2).ExecuteTurn(emptyTactical);
            Assert.Less(deck.Deck.Count, deckBefore);
        }

        #endregion

        #region Points500 Multi-Round & Reset

        [Test]
        public void Points500_AccumulatesScoresAcrossRounds_PreservesOnNextRound_AndWinsAtTarget()
        {
            var (gm, _, pm, _, _) = CreateFullGameHarness();
            SetPrivateField(gm, "targetWinScore", 150);

            gm.StartGame(2, PenaltyStackingRule.Escalating, MatchMode.Points500, AiDifficulty.Tactical);

            Assert.AreEqual(1, gm.CurrentRound);
            Assert.IsTrue(gm.IsMatchActive);
            Assert.IsFalse(gm.IsWaitingForNextRound);
            Assert.AreEqual(0, gm.PlayerScores["You"]);
            Assert.AreEqual(0, gm.PlayerScores["AI Player 1"]);
            Assert.AreEqual(0, gm.PlayerScores["AI Player 2"]);

            // Round 1: "You" wins with 100 opponent points (< 150 target)
            var r1Winner = pm.Players[0];
            r1Winner.Hand.Clear();
            pm.Players[1].Hand.Clear();
            pm.Players[1].AddCard(new Card(13, "Wild", CardType_UNO.Wild_ColorChange)); // 50
            pm.Players[2].Hand.Clear();
            pm.Players[2].AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour));   // 50

            InvokeHandlePlayerVictory(gm, r1Winner);

            Assert.IsFalse(gm.IsMatchActive);
            Assert.IsTrue(gm.IsWaitingForNextRound);
            Assert.AreEqual(100, gm.PlayerScores["You"]);

            // StartNextRound increments round, resets round state, preserves scores & settings
            gm.StartNextRound();

            Assert.AreEqual(2, gm.CurrentRound);
            Assert.IsTrue(gm.IsMatchActive);
            Assert.IsFalse(gm.IsWaitingForNextRound);
            Assert.AreEqual(100, gm.PlayerScores["You"]);
            Assert.AreEqual(PenaltyStackingRule.Escalating, gm.ActiveStackingRule);
            Assert.AreEqual(MatchMode.Points500, gm.ActiveMatchMode);
            Assert.AreEqual(AiDifficulty.Tactical, gm.ActiveAiDifficulty);
            Assert.AreEqual(7, pm.Players[0].CardsLeft);

            // Round 2: "You" earns 60 more points -> total 160 (>= 150 target) -> Match Win!
            var r2Winner = pm.Players[0];
            r2Winner.Hand.Clear();
            pm.Players[1].Hand.Clear();
            pm.Players[1].AddCard(new Card(10, "Red", CardType_UNO.Skip));     // 20
            pm.Players[1].AddCard(new Card(11, "Red", CardType_UNO.Reverse));  // 20
            pm.Players[2].Hand.Clear();
            pm.Players[2].AddCard(new Card(12, "Blue", CardType_UNO.DrawTwo)); // 20

            InvokeHandlePlayerVictory(gm, r2Winner);

            Assert.AreEqual(160, gm.PlayerScores["You"]);
            Assert.IsFalse(gm.IsMatchActive);
            Assert.IsFalse(gm.IsWaitingForNextRound);
        }

        [Test]
        public void RestartGame_And_StopGame_ResetScoresAndRoundNumber()
        {
            var (gm, deck, pm, _, _) = CreateFullGameHarness();
            SetPrivateField(gm, "targetWinScore", 500);
            gm.StartGame(1, PenaltyStackingRule.Off, MatchMode.Points500, AiDifficulty.Casual);

            pm.Players[0].Hand.Clear();
            pm.Players[1].Hand.Clear();
            pm.Players[1].AddCard(new Card(14, "Wild", CardType_UNO.Wild_DrawFour)); // 50 pts

            InvokeHandlePlayerVictory(gm, pm.Players[0]);
            Assert.AreEqual(50, gm.PlayerScores["You"]);
            Assert.IsTrue(gm.IsWaitingForNextRound);

            gm.StartNextRound();
            Assert.AreEqual(2, gm.CurrentRound);
            Assert.AreEqual(50, gm.PlayerScores["You"]);

            // RestartGame resets scores and round to 1 while preserving settings
            gm.RestartGame();
            Assert.AreEqual(1, gm.CurrentRound);
            Assert.AreEqual(0, gm.PlayerScores["You"]);
            Assert.AreEqual(0, gm.PlayerScores["AI Player 1"]);
            Assert.IsFalse(gm.IsWaitingForNextRound);
            Assert.AreEqual(PenaltyStackingRule.Off, gm.ActiveStackingRule);
            Assert.AreEqual(MatchMode.Points500, gm.ActiveMatchMode);
            Assert.AreEqual(AiDifficulty.Casual, gm.ActiveAiDifficulty);

            // StopGame clears scores, round state, and piles
            gm.StopGame();
            Assert.AreEqual(1, gm.CurrentRound);
            Assert.AreEqual(0, gm.PlayerScores.Count);
            Assert.IsFalse(gm.IsMatchActive);
            Assert.IsFalse(gm.IsWaitingForNextRound);
            Assert.AreEqual(0, deck.Deck.Count);
            Assert.AreEqual(0, deck.DiscardPile.Count);
        }

        [Test]
        public void QuickMatch_VictoryEndsMatchImmediatelyWithoutWaitingForNextRound()
        {
            var (gm, _, pm, _, _) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Matching, MatchMode.QuickMatch, AiDifficulty.Standard);

            pm.Players[0].Hand.Clear();
            pm.Players[1].Hand.Clear();
            pm.Players[1].AddCard(new Card(5, "Red", CardType_UNO.Number)); // 5 pts (< 500)

            InvokeHandlePlayerVictory(gm, pm.Players[0]);

            Assert.IsFalse(gm.IsMatchActive);
            Assert.IsFalse(gm.IsWaitingForNextRound);
            Assert.AreEqual(5, gm.PlayerScores["You"]);
        }

        #endregion

        #region UIManager Setup Cycling & EndScreen

        [Test]
        public void UIManager_SetupOptionCycles_UpdateSelectionsAndLabels()
        {
            var (_, _, _, _, ui) = CreateFullGameHarness();
            var stackingTxt = CreateTmpText("StackingTxt");
            var modeTxt = CreateTmpText("ModeTxt");
            var diffTxt = CreateTmpText("DiffTxt");

            SetPrivateField(ui, "stackingRuleButtonText", stackingTxt);
            SetPrivateField(ui, "matchModeButtonText", modeTxt);
            SetPrivateField(ui, "aiDifficultyButtonText", diffTxt);

            // Defaults: Matching -> Escalating -> Off -> Matching
            ui.OnCycleStackingRuleClicked();
            Assert.AreEqual(PenaltyStackingRule.Escalating, ui.SelectedStackingRule);
            Assert.AreEqual("Stacking: Escalating", stackingTxt.text);

            ui.OnCycleStackingRuleClicked();
            Assert.AreEqual(PenaltyStackingRule.Off, ui.SelectedStackingRule);
            Assert.AreEqual("Stacking: Off", stackingTxt.text);

            ui.OnCycleStackingRuleClicked();
            Assert.AreEqual(PenaltyStackingRule.Matching, ui.SelectedStackingRule);
            Assert.AreEqual("Stacking: Matching", stackingTxt.text);

            // QuickMatch <-> Points500
            ui.OnCycleMatchModeClicked();
            Assert.AreEqual(MatchMode.Points500, ui.SelectedMatchMode);
            Assert.AreEqual("Mode: 500 Points", modeTxt.text);

            ui.OnCycleMatchModeClicked();
            Assert.AreEqual(MatchMode.QuickMatch, ui.SelectedMatchMode);
            Assert.AreEqual("Mode: Quick Match", modeTxt.text);

            // Standard -> Tactical -> Casual -> Standard
            ui.OnCycleAiDifficultyClicked();
            Assert.AreEqual(AiDifficulty.Tactical, ui.SelectedAiDifficulty);
            Assert.AreEqual("AI: Tactical", diffTxt.text);

            ui.OnCycleAiDifficultyClicked();
            Assert.AreEqual(AiDifficulty.Casual, ui.SelectedAiDifficulty);
            Assert.AreEqual("AI: Casual", diffTxt.text);

            ui.OnCycleAiDifficultyClicked();
            Assert.AreEqual(AiDifficulty.Standard, ui.SelectedAiDifficulty);
            Assert.AreEqual("AI: Standard", diffTxt.text);
        }

        [Test]
        public void UIManager_DisplayGameOver_FormatsPoints500RoundVsMatchWinLabels()
        {
            var (gm, _, pm, _, ui) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Matching, MatchMode.Points500, AiDifficulty.Standard);

            var winnerTxt = CreateTmpText("WinnerTxt");
            var scoreboardTxt = CreateTmpText("ScoreboardTxt");
            var playAgainTxt = CreateTmpText("PlayAgainTxt");

            SetPrivateField(ui, "winnerNameText", winnerTxt);
            SetPrivateField(ui, "scoreboardText", scoreboardTxt);
            SetPrivateField(ui, "playAgainButtonText", playAgainTxt);

            var scores = new Dictionary<string, int>
            {
                { pm.Players[0].Name, 140 },
                { pm.Players[1].Name, 35 }
            };

            ui.DisplayGameOver("You", 140, MatchMode.Points500, 1, scores, isWaitingForNextRound: true);
            Assert.AreEqual("Round 1 Winner: You (+140 pts)", winnerTxt.text);
            Assert.AreEqual("Next Round", playAgainTxt.text);
            Assert.AreEqual("You: 140 | AI Player 1: 35", scoreboardTxt.text);

            scores["You"] = 520;
            ui.DisplayGameOver("You", 380, MatchMode.Points500, 2, scores, isWaitingForNextRound: false);
            Assert.AreEqual("You Wins the Match! (520 pts)", winnerTxt.text);
            Assert.AreEqual("Play Again!", playAgainTxt.text);
            Assert.AreEqual("You: 520 | AI Player 1: 35", scoreboardTxt.text);
        }

        #endregion
    }
}
