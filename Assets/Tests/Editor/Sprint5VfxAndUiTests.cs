using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class Sprint5VfxAndUiTests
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

            typeof(VfxManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            typeof(GameManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            Time.timeScale = 1f;
        }

        private VfxManager CreateVfxManager(bool invokeAwake = true)
        {
            var go = new GameObject("TestVfxManager");
            createdObjects.Add(go);

            var vfx = go.AddComponent<VfxManager>();
            if (invokeAwake)
            {
                typeof(VfxManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(vfx, null);
            }

            return vfx;
        }

        [Test]
        public void VfxManager_GetUnoColor_MapsStandardAndFallbackColors()
        {
            AssertColorClose(Colors.FromHex("FF5555"), VfxManager.GetUnoColor("Red"));
            AssertColorClose(Colors.FromHex("FF5555"), VfxManager.GetUnoColor(" red "));
            AssertColorClose(Colors.FromHex("55AA55"), VfxManager.GetUnoColor("Green"));
            AssertColorClose(Colors.FromHex("5555FD"), VfxManager.GetUnoColor("Blue"));
            AssertColorClose(Colors.FromHex("FFAA00"), VfxManager.GetUnoColor("Yellow"));
            AssertColorClose(Colors.FromHex("FFD166"), VfxManager.GetUnoColor("Wild"));
            AssertColorClose(Colors.FromHex("FFD166"), VfxManager.GetUnoColor(""));
            AssertColorClose(Colors.FromHex("FFD166"), VfxManager.GetUnoColor(null));
            AssertColorClose(Colors.FromHex("FFD166"), VfxManager.GetUnoColor("UnknownColor"));
        }

        [Test]
        public void VfxManager_CallsInEditModeAndWithMissingPrefabs_DoNotThrow()
        {
            VfxManager vfx = CreateVfxManager();

            Assert.DoesNotThrow(() =>
            {
                vfx.PlayCardBurst("Red");
                vfx.PlayWildColorWave("Blue");
                vfx.PlayPenaltyImpact(2);
                vfx.PlayPenaltyImpact(4);
                vfx.PlayUnoBurst();
                vfx.PlayVictoryConfetti();
                vfx.StopAllVfx();
            });

            Assert.AreEqual(0, vfx.ActiveSystemCount);
        }

        [Test]
        public void VfxManager_SingletonLifecycle_SetsAndClearsInstance()
        {
            VfxManager vfx = CreateVfxManager(invokeAwake: true);
            Assert.AreSame(vfx, VfxManager.Instance);

            typeof(VfxManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(vfx, null);
            Assert.IsNull(VfxManager.Instance);
        }

        [Test]
        public void GameManager_WithWiredVfxManager_CallsVfxSafelyInEditMode()
        {
            var root = new GameObject("Sprint5GameHarness");
            createdObjects.Add(root);

            var gm = root.AddComponent<GameManager>();
            var vfx = root.AddComponent<VfxManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
            typeof(VfxManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(vfx, null);

            typeof(GameManager).GetField("vfxManager", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(gm, vfx);

            Assert.AreSame(vfx, gm.GetVfxManager());
            Assert.DoesNotThrow(() =>
            {
                gm.StopGame();
                vfx.StopAllVfx();
            });
        }

        [Test]
        public void Sprint5ArtAssets_LoadCleanlyAsSpritesAndTextures()
        {
            string[] uiSprites =
            {
                "Assets/Art/UI/uno_table_bg.png",
                "Assets/Art/UI/uno_btn_9slice.png",
                "Assets/Art/UI/color_orb.png",
            };

            foreach (string path in uiSprites)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, $"Expected UI sprite at {path}");
            }

            var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/uno_btn_9slice.png");
            Assert.Greater(btnSprite.border.x, 0f, "uno_btn_9slice sprite should have a left 9-slice border.");
            Assert.Greater(btnSprite.border.z, 0f, "uno_btn_9slice sprite should have a right 9-slice border.");

            string[] vfxTextures =
            {
                "Assets/Art/VFX/vfx_spark_soft.png",
                "Assets/Art/VFX/vfx_glow_ring.png",
                "Assets/Art/VFX/vfx_confetti.png",
            };

            foreach (string path in vfxTextures)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(tex, $"Expected VFX texture at {path}");
            }
        }

        [TestCase("Assets/Prefabs/VFX/VFX_CardPlayBurst.prefab")]
        [TestCase("Assets/Prefabs/VFX/VFX_WildColorWave.prefab")]
        [TestCase("Assets/Prefabs/VFX/VFX_PenaltyImpact.prefab")]
        [TestCase("Assets/Prefabs/VFX/VFX_UnoBurst.prefab")]
        [TestCase("Assets/Prefabs/VFX/VFX_VictoryConfetti.prefab")]
        public void Sprint5VfxPrefabs_ExistAndUseActivePipelineParticleShader(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"Missing VFX prefab at {prefabPath}");

            var ps = prefab.GetComponent<ParticleSystem>();
            Assert.IsNotNull(ps, $"Root ParticleSystem missing on {prefabPath}");
            Assert.IsFalse(ps.main.playOnAwake, $"{prefabPath} should have playOnAwake disabled.");
            Assert.AreEqual(ParticleSystemStopAction.Destroy, ps.main.stopAction, $"{prefabPath} should auto-destroy on stop.");

            var renderers = prefab.GetComponentsInChildren<ParticleSystemRenderer>(true);
            Assert.Greater(renderers.Length, 0, $"{prefabPath} should have at least one ParticleSystemRenderer.");

            string expectedShader = GraphicsSettings.currentRenderPipeline != null
                ? "Universal Render Pipeline/Particles/Unlit"
                : "Particles/Standard Unlit";

            foreach (ParticleSystemRenderer r in renderers)
            {
                Assert.IsNotNull(r.sharedMaterial, $"Null material on {prefabPath}");
                Assert.IsNotNull(r.sharedMaterial.shader, $"Null shader on {prefabPath}");
                Assert.AreEqual(
                    expectedShader,
                    r.sharedMaterial.shader.name,
                    $"{prefabPath} must use active render pipeline particle shader ({expectedShader}).");
            }
        }

        [Test]
        public void UIManager_MenuScroll_StepAndDynamicSpeedControl_MovesSmoothlyAndWraps()
        {
            var (ui, cards) = CreateMenuScrollHarness(cardCount: 4, step: 200f);
            ui.SetMenuScrollWave(0f, 0f, 0f);
            ui.SetMenuScrollSpeed(100f, immediate: true);

            ui.StepMenuScroll(0.5f); // +50px
            Assert.AreEqual(50f, cards[0].anchoredPosition.x, 0.01f);
            Assert.AreEqual(250f, cards[1].anchoredPosition.x, 0.01f);
            Assert.AreEqual(-350f, cards[2].anchoredPosition.x, 0.01f); // wrapped smoothly from +450 to -350

            ui.SetMenuScrollSpeedMultiplier(2f, immediate: false);
            ui.StepMenuScroll(0.1f); // ramps toward 200 (100 + 360*0.1 = 136)
            Assert.Greater(ui.MenuScrollSpeed, 100f);
            Assert.LessOrEqual(ui.MenuScrollSpeed, 200f);
            Assert.AreEqual(200f, ui.TargetMenuScrollSpeed, 0.01f);

            ui.PauseMenuScroll(true, immediate: true);
            float frozenX = cards[0].anchoredPosition.x;
            ui.StepMenuScroll(0.5f);
            Assert.AreEqual(0f, ui.MenuScrollSpeed, 0.01f);
            Assert.AreEqual(frozenX, cards[0].anchoredPosition.x, 0.001f);

            ui.PauseMenuScroll(false, immediate: true);
            ui.SetMenuScrollSpeedMultiplier(1f, immediate: true);
            ui.SetMenuScrollSpeed(-120f, immediate: true);
            ui.StepMenuScroll(0.25f); // -30px reverse
            Assert.AreEqual(frozenX - 30f, cards[0].anchoredPosition.x, 0.05f);
        }

        [Test]
        public void UIManager_MenuScrollWave_AppliesSmoothVerticalBobAndTilt()
        {
            var (ui, cards) = CreateMenuScrollHarness(cardCount: 4, step: 200f);
            ui.SetMenuScrollWave(6f, 2f, 2.5f);
            ui.SetMenuScrollSpeed(80f, immediate: true);

            ui.StepMenuScroll(0.35f);

            foreach (RectTransform card in cards)
            {
                Assert.GreaterOrEqual(card.anchoredPosition.y, -0.01f);
                Assert.LessOrEqual(card.anchoredPosition.y, 12.01f);

                float zAngle = Mathf.DeltaAngle(0f, card.localEulerAngles.z);
                Assert.LessOrEqual(Mathf.Abs(zAngle), 2.51f);
            }
        }

        [Test]
        public void Card_Constructor_PreservesExplicitTypeAndInfersWhenOmitted()
        {
            var explicitCard = new Card(0, "Red", CardType_UNO.Skip);
            Assert.AreEqual(CardType_UNO.Skip, explicitCard.Type);

            var inferredWild = new Card(13, "Wild");
            Assert.AreEqual(CardType_UNO.Wild_ColorChange, inferredWild.Type);
            Assert.IsTrue(inferredWild.IsWild);
        }

        [Test]
        public void Colors_FromHex_SupportsOptionalHashAndRejectsNullOrEmpty()
        {
            AssertColorClose(Colors.UnoRed, Colors.FromHex("#FF5555"));
            AssertColorClose(Colors.UnoBlue, Colors.FromHex("5555FD"));
            Assert.Throws<FormatException>(() => Colors.FromHex(null));
            Assert.Throws<FormatException>(() => Colors.FromHex(""));
            Assert.Throws<FormatException>(() => Colors.FromHex("FFF"));
        }

        [Test]
        public void CardDatabase_WithNullList_HandlesLookupsSafely()
        {
            var db = ScriptableObject.CreateInstance<CardDatabase>();
            createdObjects.Add(db);
            db.cardData = null;

            Assert.IsNull(db.GetCardData(5, "Red"));
            Assert.AreEqual(0, db.CreateFullDeck().Count);
        }

        [Test]
        public void UIManager_OnWildColorChosen_BlockedWhenPausedOrRulesOpen()
        {
            var host = new GameObject("WildGuardTest", typeof(RectTransform));
            createdObjects.Add(host);
            var gm = host.AddComponent<GameManager>();
            var ui = host.AddComponent<UIManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);

            var rulesPanel = new GameObject("RulesModal");
            createdObjects.Add(rulesPanel);
            rulesPanel.SetActive(false);
            SetPrivateField(ui, "rulesPanel", rulesPanel);
            SetPrivateField(ui, "pendingWildCard", new Card(13, "Wild", CardType_UNO.Wild_ColorChange));

            // Blocked while paused
            Time.timeScale = 0f;
            ui.OnWildColorChosen("Blue");
            Assert.IsFalse(ui.HasHumanPlayerMadeMove());

            // Blocked while Rules modal is open
            Time.timeScale = 1f;
            rulesPanel.SetActive(true);
            ui.OnWildColorChosen("Blue");
            Assert.IsFalse(ui.HasHumanPlayerMadeMove());
        }

        [Test]
        public void AiPlayer_DrawCard_ResetsUnoCalledWhenCardsExceedOne()
        {
            var host = new GameObject("AiUnoResetTest");
            createdObjects.Add(host);
            var gm = host.AddComponent<GameManager>();
            var deck = host.AddComponent<DeckManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
            SetPrivateField(gm, "deckManager", deck);

            deck.InitializeDeck(new[] { new Card(4, "Blue", CardType_UNO.Number), new Card(5, "Green", CardType_UNO.Number) });
            deck.DiscardCard(new Card(9, "Red", CardType_UNO.Number));

            var ai = new AiPlayer("AI Player 1");
            ai.AddCard(new Card(2, "Red", CardType_UNO.Number));
            gm.NotifyUnoCalled(ai);
            Assert.IsTrue(gm.HasCalledUno(ai));

            ai.DrawCard();
            Assert.AreEqual(2, ai.CardsLeft);
            Assert.IsFalse(gm.HasCalledUno(ai), "Drawing back to >= 2 cards should clear stale UNO state for AI.");
        }

        [Test]
        public void GameManager_ApplyPendingPenaltyDraws_ResetsUnoCalledWhenCardsExceedOne()
        {
            var host = new GameObject("PenaltyUnoResetTest");
            createdObjects.Add(host);
            var gm = host.AddComponent<GameManager>();
            var deck = host.AddComponent<DeckManager>();
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, null);
            SetPrivateField(gm, "deckManager", deck);
            SetPrivateField(gm, "pendingDrawCount", 2);

            deck.InitializeDeck(new[] { new Card(1, "Red", CardType_UNO.Number), new Card(2, "Red", CardType_UNO.Number) });

            var ai = new AiPlayer("AI Bluffer");
            ai.AddCard(new Card(7, "Yellow", CardType_UNO.Number));
            gm.NotifyUnoCalled(ai);
            Assert.IsTrue(gm.HasCalledUno(ai));

            typeof(GameManager).GetMethod("ApplyPendingPenaltyDraws", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(gm, new object[] { ai });

            Assert.AreEqual(3, ai.CardsLeft);
            Assert.IsFalse(gm.HasCalledUno(ai), "Penalty draws raising hand above 1 card should clear stale UNO state.");
        }

        private (UIManager ui, List<RectTransform> cards) CreateMenuScrollHarness(int cardCount, float step)
        {
            var host = new GameObject("MenuScrollTestUI", typeof(RectTransform));
            createdObjects.Add(host);
            var ui = host.AddComponent<UIManager>();

            var cards = new List<RectTransform>();
            for (int i = 0; i < cardCount; i++)
            {
                var cardGo = new GameObject($"ScrollCard_{i}", typeof(RectTransform));
                cardGo.transform.SetParent(host.transform, false);
                createdObjects.Add(cardGo);
                cards.Add(cardGo.GetComponent<RectTransform>());
            }

            SetPrivateField(ui, "scrollingCards", cards);
            SetPrivateField(ui, "menuCardStep", step);
            SetPrivateField(ui, "menuScrollSpan", cardCount * step);
            SetPrivateField(ui, "scrollOffset", 0f);
            return (ui, cards);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing private field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void AssertColorClose(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.01f);
            Assert.AreEqual(expected.g, actual.g, 0.01f);
            Assert.AreEqual(expected.b, actual.b, 0.01f);
            Assert.AreEqual(expected.a, actual.a, 0.01f);
        }
    }
}
