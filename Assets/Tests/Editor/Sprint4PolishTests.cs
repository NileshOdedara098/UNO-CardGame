using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class Sprint4PolishTests
    {
        private const string MutePrefKey = "UNO_SFX_Muted";

        private readonly List<Object> createdObjects = new List<Object>();
        private GameManager activeGameManager;
        private bool hadOriginalMutePref;
        private int originalMutePrefValue;

        [SetUp]
        public void SetUp()
        {
            hadOriginalMutePref = PlayerPrefs.HasKey(MutePrefKey);
            originalMutePrefValue = hadOriginalMutePref ? PlayerPrefs.GetInt(MutePrefKey, 0) : 0;
            PlayerPrefs.DeleteKey(MutePrefKey);
        }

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

            if (hadOriginalMutePref)
            {
                PlayerPrefs.SetInt(MutePrefKey, originalMutePrefValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(MutePrefKey);
            }
            PlayerPrefs.Save();

            typeof(GameManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            typeof(AudioManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
        }

        private AudioManager CreateAudioManager(bool invokeAwake = true)
        {
            var go = new GameObject("TestAudioManager");
            createdObjects.Add(go);

            var audio = go.AddComponent<AudioManager>();
            if (invokeAwake)
            {
                typeof(AudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(audio, null);
            }

            return audio;
        }

        private (GameManager gm, DeckManager deck, PlayerManager pm, TurnManager tm, UIManager ui, AudioManager audio) CreateFullGameHarness(int deckCardCount = 60)
        {
            var root = new GameObject("Sprint4TestGameHarness");
            createdObjects.Add(root);

            var gm = root.AddComponent<GameManager>();
            activeGameManager = gm;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);

            var audio = root.AddComponent<AudioManager>();
            typeof(AudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(audio, null);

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
            SetPrivateField(gm, "audioManager", audio);

            return (gm, deck, pm, tm, ui, audio);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing private field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void SetGameStateToPlayerTurn(GameManager gm, IPlayer player)
        {
            var stateEnumType = typeof(GameManager).GetNestedType("GameState", BindingFlags.NonPublic);
            Assert.IsNotNull(stateEnumType, "Missing private enum 'GameState' on GameManager");
            object playerTurnState = Enum.Parse(stateEnumType, "PlayerTurn");
            SetPrivateField(gm, "currentState", playerTurnState);
            SetPrivateField(gm, "currentPlayer", player);
        }

        private TMP_Text CreateTmpText(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            createdObjects.Add(go);
            return go.GetComponent<TextMeshProUGUI>();
        }

        private PlayerProfiles CreateProfileSlot(string playerName)
        {
            var go = new GameObject($"Profile_{playerName}", typeof(RectTransform));
            createdObjects.Add(go);

            var nameTxt = CreateTmpText($"Name_{playerName}");
            nameTxt.transform.SetParent(go.transform, false);
            nameTxt.text = playerName;
            nameTxt.color = Color.white;

            var handTxt = CreateTmpText($"Hand_{playerName}");
            handTxt.transform.SetParent(go.transform, false);
            handTxt.text = "7";
            handTxt.color = Color.white;

            return new PlayerProfiles
            {
                PlayerProfileGO = go,
                PlayerNamesTexts = nameTxt,
                PlayerHandTexts = handTxt
            };
        }

        #region AudioManager Tests

        [Test]
        public void AudioManager_EnsureInitialized_GeneratesValidNonNullClips()
        {
            var audio = CreateAudioManager(invokeAwake: false);
            audio.EnsureInitialized();

            var source = audio.GetComponent<AudioSource>();
            Assert.IsNotNull(source);
            Assert.IsFalse(source.playOnAwake);

            var clips = new[]
            {
                audio.CardPlayClip,
                audio.CardDrawClip,
                audio.SkipClip,
                audio.ReverseClip,
                audio.PenaltyClip,
                audio.UnoClip,
                audio.ChallengeWinClip,
                audio.ChallengeLoseClip,
                audio.VictoryClip,
                audio.ButtonClickClip
            };

            foreach (var clip in clips)
            {
                Assert.IsNotNull(clip);
                Assert.Greater(clip.samples, 0, $"Clip '{clip.name}' has no samples.");
                Assert.Greater(clip.length, 0f, $"Clip '{clip.name}' has non-positive length.");
            }
        }

        [Test]
        public void AudioManager_SetMuted_And_ToggleMute_UpdateAudioSourceAndPlayerPrefs()
        {
            var audio = CreateAudioManager(invokeAwake: true);
            var source = audio.GetComponent<AudioSource>();
            Assert.IsNotNull(source);

            Assert.IsFalse(audio.IsMuted);
            Assert.IsFalse(source.mute);

            audio.SetMuted(true);
            Assert.IsTrue(audio.IsMuted);
            Assert.IsTrue(source.mute);
            Assert.AreEqual(1, PlayerPrefs.GetInt(MutePrefKey, 0));

            audio.ToggleMute();
            Assert.IsFalse(audio.IsMuted);
            Assert.IsFalse(source.mute);
            Assert.AreEqual(0, PlayerPrefs.GetInt(MutePrefKey, -1));

            audio.ToggleMute();
            Assert.IsTrue(audio.IsMuted);
            Assert.IsTrue(source.mute);
            Assert.AreEqual(1, PlayerPrefs.GetInt(MutePrefKey, 0));
        }

        [Test]
        public void AudioManager_AllPlayMethods_AreSafeInEditMode_UnmutedMutedAndInactive()
        {
            var audio = CreateAudioManager(invokeAwake: true);

            void InvokeAllPlayMethods()
            {
                audio.PlayCard();
                audio.PlayDraw();
                audio.PlaySkip();
                audio.PlayReverse();
                audio.PlayPenalty();
                audio.PlayUno();
                audio.PlayChallengeResult(true);
                audio.PlayChallengeResult(false);
                audio.PlayVictory();
                audio.PlayButtonClick();
            }

            Assert.DoesNotThrow(InvokeAllPlayMethods);

            audio.SetMuted(true);
            Assert.DoesNotThrow(InvokeAllPlayMethods);

            audio.SetMuted(false);
            audio.gameObject.SetActive(false);
            Assert.DoesNotThrow(InvokeAllPlayMethods);
        }

        #endregion

        #region Active Turn Highlight & UNO Badges

        [Test]
        public void UIManager_SetActivePlayerHighlight_ScalesActiveTo108Gold_ResetsInactive()
        {
            var (_, _, _, _, ui, _) = CreateFullGameHarness();

            var p1 = new HumanPlayer("You");
            var p2 = new AiPlayer("AI Player 1");
            var p3 = new AiPlayer("AI Player 2");

            var slot1 = CreateProfileSlot(p1.Name);
            var slot2 = CreateProfileSlot(p2.Name);
            var slot3 = CreateProfileSlot(p3.Name);
            ui.PlayerProfiles = new List<PlayerProfiles> { slot1, slot2, slot3 };

            var expectedGold = new Color(1f, 0.85f, 0.25f, 1f);

            ui.SetActivePlayerHighlight(p2);
            Assert.AreEqual(1.0f, slot1.PlayerProfileGO.transform.localScale.x, 0.001f);
            Assert.AreEqual(Color.white, slot1.PlayerNamesTexts.color);
            Assert.AreEqual(1.08f, slot2.PlayerProfileGO.transform.localScale.x, 0.001f);
            Assert.AreEqual(1.08f, slot2.PlayerProfileGO.transform.localScale.y, 0.001f);
            Assert.AreEqual(expectedGold, slot2.PlayerNamesTexts.color);
            Assert.AreEqual(1.0f, slot3.PlayerProfileGO.transform.localScale.x, 0.001f);
            Assert.AreEqual(Color.white, slot3.PlayerNamesTexts.color);

            // Clearing highlight resets all slots
            ui.SetActivePlayerHighlight(null);
            foreach (var slot in ui.PlayerProfiles)
            {
                Assert.AreEqual(Vector3.one, slot.PlayerProfileGO.transform.localScale);
                Assert.AreEqual(Color.white, slot.PlayerNamesTexts.color);
            }
        }

        [Test]
        public void UIManager_UpdatePlayerCardCount_ShowsUnoBadgeOnlyAtOneCardWithUnoCalled()
        {
            var (gm, _, _, _, ui, _) = CreateFullGameHarness();
            var human = new HumanPlayer("You");
            var slot = CreateProfileSlot(human.Name);
            ui.PlayerProfiles = new List<PlayerProfiles> { slot };

            Color expectedUnoGold = new Color(1f, 209f / 255f, 102f / 255f, 1f);

            // 1 card + unoCalled = true -> "1  UNO!" in #FFD166
            human.AddCard(new Card(4, "Red", CardType_UNO.Number));
            Assert.AreEqual(1, human.CardsLeft);
            ui.UpdatePlayerCardCount(human, true);
            Assert.AreEqual("1  UNO!", slot.PlayerHandTexts.text);
            Assert.AreEqual(expectedUnoGold.r, slot.PlayerHandTexts.color.r, 0.004f);
            Assert.AreEqual(expectedUnoGold.g, slot.PlayerHandTexts.color.g, 0.004f);
            Assert.AreEqual(expectedUnoGold.b, slot.PlayerHandTexts.color.b, 0.004f);

            // 1 card + unoCalled = false -> "1" in white
            ui.UpdatePlayerCardCount(human, false);
            Assert.AreEqual("1", slot.PlayerHandTexts.text);
            Assert.AreEqual(Color.white, slot.PlayerHandTexts.color);

            // 2 cards + unoCalled = true -> reverts to "2" in white
            human.AddCard(new Card(7, "Blue", CardType_UNO.Number));
            Assert.AreEqual(2, human.CardsLeft);
            ui.UpdatePlayerCardCount(human, true);
            Assert.AreEqual("2", slot.PlayerHandTexts.text);
            Assert.AreEqual(Color.white, slot.PlayerHandTexts.color);

            // 1-arg overload reads GameManager.HasCalledUno(player)
            human.Hand.RemoveAt(1);
            Assert.AreEqual(1, human.CardsLeft);
            gm.NotifyUnoCalled(human);
            ui.UpdatePlayerCardCount(human);
            Assert.AreEqual("1  UNO!", slot.PlayerHandTexts.text);

            gm.ResetUnoStatus(human);
            ui.UpdatePlayerCardCount(human);
            Assert.AreEqual("1", slot.PlayerHandTexts.text);
            Assert.AreEqual(Color.white, slot.PlayerHandTexts.color);
        }

        #endregion

        #region Rules Modal, Guards & Mute Button

        [Test]
        public void UIManager_RulesOpenAndClose_ToggleRulesPanelAndIsRulesOpen()
        {
            var (_, _, _, _, ui, _) = CreateFullGameHarness();
            Assert.IsFalse(ui.IsRulesOpen());

            var rulesGo = new GameObject("RulesPanel");
            createdObjects.Add(rulesGo);
            rulesGo.SetActive(false);
            SetPrivateField(ui, "rulesPanel", rulesGo);

            Assert.IsFalse(ui.IsRulesOpen());

            ui.OnOpenRulesClicked();
            Assert.IsTrue(rulesGo.activeSelf);
            Assert.IsTrue(ui.IsRulesOpen());

            ui.OnCloseRulesClicked();
            Assert.IsFalse(rulesGo.activeSelf);
            Assert.IsFalse(ui.IsRulesOpen());
        }

        [Test]
        public void RulesModalOpen_BlocksDrawCard_EndTurn_SortHand_And_CardClickPlay()
        {
            var (gm, deck, pm, tm, ui, _) = CreateFullGameHarness();
            gm.StartGame(1, PenaltyStackingRule.Matching, MatchMode.QuickMatch, AiDifficulty.Standard);

            var human = (HumanPlayer)pm.Players[0];
            SetGameStateToPlayerTurn(gm, human);
            Assert.AreSame(human, tm.GetCurrentPlayer());

            var topCard = new Card(3, "Red", CardType_UNO.Number);
            deck.DiscardCard(topCard);
            gm.SetWildColor("Red");

            human.Hand.Clear();
            var wildCard = new Card(14, "Wild", CardType_UNO.Wild_DrawFour);
            var redPlayable = new Card(5, "Red", CardType_UNO.Number);
            human.AddCard(wildCard);
            human.AddCard(redPlayable);

            var rulesGo = new GameObject("RulesPanel");
            createdObjects.Add(rulesGo);
            rulesGo.SetActive(true);
            SetPrivateField(ui, "rulesPanel", rulesGo);
            Assert.IsTrue(ui.IsRulesOpen());

            // 1. CanHumanDrawCard blocked while rules open
            Assert.IsFalse(gm.CanHumanDrawCard());

            // 2. OnSortHandClicked blocked while rules open
            ui.OnSortHandClicked();
            Assert.AreSame(wildCard, human.Hand[0], "Sort should be blocked while rules modal is open.");

            // 3. Card_UI.OnClickPlayCard blocked while rules open
            var cardUiGo = new GameObject("TestCardUI");
            createdObjects.Add(cardUiGo);
            var cardUi = cardUiGo.AddComponent<Card_UI>();
            cardUi.CardData = redPlayable;
            cardUi.OnClickPlayCard();
            Assert.AreEqual(2, human.CardsLeft);
            Assert.AreSame(topCard, deck.TopDiscardCard);

            // 4. OnEndTurnClicked blocked while rules open (even after drawing a playable card)
            rulesGo.SetActive(false);
            Assert.IsTrue(gm.CanHumanDrawCard());
            deck.Deck.Insert(0, new Card(8, "Red", CardType_UNO.Number));
            human.DrawCardAction();
            Assert.IsTrue(human.HasDrawnThisTurn);
            Assert.IsFalse(ui.HasHumanPlayerMadeMove());

            rulesGo.SetActive(true);
            ui.OnEndTurnClicked();
            Assert.IsTrue(human.HasDrawnThisTurn);
            Assert.IsFalse(ui.HasHumanPlayerMadeMove());

            // Closing rules restores all actions
            rulesGo.SetActive(false);
            ui.OnSortHandClicked();
            Assert.AreSame(redPlayable, human.Hand[0], "Red card should sort before Wild once rules modal closes.");

            ui.OnEndTurnClicked();
            Assert.IsFalse(human.HasDrawnThisTurn);
            Assert.IsTrue(ui.HasHumanPlayerMadeMove());

            // Reset move flag and verify Card_UI.OnClickPlayCard works once rules closed
            ui.SetHumanPlayerMadeMove(false);
            cardUi.OnClickPlayCard();
            Assert.AreSame(redPlayable, deck.TopDiscardCard);
            Assert.IsFalse(human.Hand.Contains(redPlayable));
        }

        [Test]
        public void UIManager_OnToggleMuteClicked_UpdatesMuteButtonText()
        {
            var (_, _, _, _, ui, audio) = CreateFullGameHarness();
            var muteText = CreateTmpText("MuteButtonText");
            SetPrivateField(ui, "muteButtonText", muteText);

            ui.RefreshMuteLabel();
            Assert.IsFalse(audio.IsMuted);
            Assert.AreEqual("SFX: ON", muteText.text);

            ui.OnToggleMuteClicked();
            Assert.IsTrue(audio.IsMuted);
            Assert.AreEqual("SFX: OFF", muteText.text);

            ui.OnToggleMuteClicked();
            Assert.IsFalse(audio.IsMuted);
            Assert.AreEqual("SFX: ON", muteText.text);
        }

        [Test]
        public void CardPool_ResetsMutatedRectTransformCoverAndButton_OnReuse()
        {
            var cardPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Card.prefab");
            Assert.IsNotNull(cardPrefab);

            var parentGo = new GameObject("TestPoolParent", typeof(RectTransform));
            createdObjects.Add(parentGo);

            var poolType = typeof(UIManager).GetNestedType("CardPool", BindingFlags.NonPublic);
            Assert.IsNotNull(poolType);
            object pool = Activator.CreateInstance(poolType, cardPrefab, 1);

            var getCard = poolType.GetMethod("GetCard", BindingFlags.Instance | BindingFlags.Public);
            var returnCard = poolType.GetMethod("ReturnCard", BindingFlags.Instance | BindingFlags.Public);

            var cardObj = (GameObject)getCard.Invoke(pool, new object[] { parentGo.transform });
            createdObjects.Add(cardObj);

            // Simulate HorizontalLayoutGroup + unplayable gameplay state mutations
            var rt = cardObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(50f, 50f);
            rt.anchoredPosition = new Vector2(123f, -45f);

            var cardUi = cardObj.GetComponent<Card_UI>();
            cardUi.CoverImageRef.enabled = true;
            cardUi.CardButtonRef.interactable = false;
            cardUi.CardButtonRef.enabled = false;
            cardUi.CardButtonRef.onClick.AddListener(() => { });

            returnCard.Invoke(pool, new object[] { cardObj });
            var reused = (GameObject)getCard.Invoke(pool, new object[] { parentGo.transform });
            Assert.AreSame(cardObj, reused);

            var reusedRt = reused.GetComponent<RectTransform>();
            var prefabRt = cardPrefab.GetComponent<RectTransform>();
            Assert.AreEqual(prefabRt.anchorMin, reusedRt.anchorMin);
            Assert.AreEqual(prefabRt.anchorMax, reusedRt.anchorMax);
            Assert.AreEqual(prefabRt.pivot, reusedRt.pivot);
            Assert.AreEqual(prefabRt.sizeDelta, reusedRt.sizeDelta);
            Assert.AreEqual(Vector2.zero, reusedRt.anchoredPosition);

            var reusedUi = reused.GetComponent<Card_UI>();
            Assert.IsNull(reusedUi.CardData);
            Assert.IsFalse(reusedUi.CoverImageRef.enabled);
            Assert.IsTrue(reusedUi.CardButtonRef.enabled);
            Assert.IsTrue(reusedUi.CardButtonRef.interactable);
        }

        #endregion
    }
}
