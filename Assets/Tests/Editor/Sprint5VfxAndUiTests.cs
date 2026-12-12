using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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

        private static void AssertColorClose(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.01f);
            Assert.AreEqual(expected.g, actual.g, 0.01f);
            Assert.AreEqual(expected.b, actual.b, 0.01f);
            Assert.AreEqual(expected.a, actual.a, 0.01f);
        }
    }
}
