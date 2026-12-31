using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class SafeAreaLayoutTests
    {
        private const string StartScenePath = "Assets/Scenes/Start.unity";
        private static readonly string[] ExpectedCanvasNames =
        {
            "Canvas_Menu",
            "NumberAi",
            "Gameplay",
            "Pause",
            "EndScreen",
        };

        private readonly List<Object> createdObjects = new List<Object>();
        private Scene openedAdditiveScene;
        private bool openedSceneForTest;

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

            if (openedSceneForTest && openedAdditiveScene.IsValid() && openedAdditiveScene.isLoaded)
            {
                EditorSceneManager.CloseScene(openedAdditiveScene, true);
                openedSceneForTest = false;
                openedAdditiveScene = default;
            }
        }

        private Scene GetStartScene()
        {
            Scene existing = SceneManager.GetSceneByPath(StartScenePath);
            if (existing.IsValid() && existing.isLoaded)
            {
                return existing;
            }

            openedAdditiveScene = EditorSceneManager.OpenScene(StartScenePath, OpenSceneMode.Additive);
            openedSceneForTest = true;
            return openedAdditiveScene;
        }

        private static GameObject FindRootObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }
            return null;
        }

        // ------------------------------------------------------------------
        // TC-01: SafeAreaFitter.CalculateNormalizedAnchors & Override API
        // ------------------------------------------------------------------

        [Test]
        public void SafeAreaFitter_CalculateNormalizedAnchors_NoInset_ReturnsFullViewport()
        {
            var (min, max) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(0, 0, 1920, 1080), 1920, 1080);
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void SafeAreaFitter_CalculateNormalizedAnchors_UltrawideCutout_ReturnsExpectedNormalizedAnchors()
        {
            var safeArea = new Rect(88, 34, 2224, 1046);
            var (min, max) = SafeAreaFitter.CalculateNormalizedAnchors(safeArea, 2400, 1080);

            Assert.AreEqual(88f / 2400f, min.x, 1e-5f);
            Assert.AreEqual(34f / 1080f, min.y, 1e-5f);
            Assert.AreEqual((88f + 2224f) / 2400f, max.x, 1e-5f);
            Assert.AreEqual((34f + 1046f) / 1080f, max.y, 1e-5f);
            Assert.IsTrue(min.x >= 0f && min.y >= 0f && max.x <= 1f && max.y <= 1f);
        }

        [Test]
        public void SafeAreaFitter_CalculateNormalizedAnchors_BottomHomeIndicatorOnly_RaisesOnlyMinY()
        {
            var (min, max) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(0, 60, 1920, 1020), 1920, 1080);

            Assert.AreEqual(0f, min.x, 1e-5f);
            Assert.Greater(min.y, 0f);
            Assert.AreEqual(60f / 1080f, min.y, 1e-5f);
            Assert.AreEqual(1f, max.x, 1e-5f);
            Assert.AreEqual(1f, max.y, 1e-5f);
        }

        [TestCase(0, 1080)]
        [TestCase(1920, 0)]
        [TestCase(-1920, -1080)]
        public void SafeAreaFitter_CalculateNormalizedAnchors_DegenerateScreenSize_FallsBackToFullViewport(int w, int h)
        {
            var (min, max) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(50, 50, 500, 500), w, h);
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void SafeAreaFitter_CalculateNormalizedAnchors_InvertedOrNegativeSizeRect_FallsBackToFullViewport()
        {
            var (min1, max1) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(-100, 0, -500, 1080), 1920, 1080);
            Assert.AreEqual(Vector2.zero, min1);
            Assert.AreEqual(Vector2.one, max1);

            var (min2, max2) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(100, 1000, 500, -200), 1920, 1080);
            Assert.AreEqual(Vector2.zero, min2);
            Assert.AreEqual(Vector2.one, max2);
        }

        [Test]
        public void SafeAreaFitter_CalculateNormalizedAnchors_NonFiniteRect_FallsBackToFullViewport()
        {
            var (min1, max1) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(float.NaN, 0, 1920, 1080), 1920, 1080);
            Assert.AreEqual(Vector2.zero, min1);
            Assert.AreEqual(Vector2.one, max1);

            var (min2, max2) = SafeAreaFitter.CalculateNormalizedAnchors(new Rect(0, 0, float.PositiveInfinity, 1080), 1920, 1080);
            Assert.AreEqual(Vector2.zero, min2);
            Assert.AreEqual(Vector2.one, max2);
        }

        [Test]
        public void SafeAreaFitter_ApplySafeArea_HonorsEdgeToggles_AndZeroesOffsets()
        {
            var go = new GameObject("SafeAreaTestObj", typeof(RectTransform));
            createdObjects.Add(go);
            var rt = go.GetComponent<RectTransform>();
            var fitter = go.AddComponent<SafeAreaFitter>();

            SetPrivateBool(fitter, "applyLeft", true);
            SetPrivateBool(fitter, "applyRight", false);
            SetPrivateBool(fitter, "applyTop", false);
            SetPrivateBool(fitter, "applyBottom", true);

            fitter.ApplySafeArea(new Rect(100, 50, 2200, 980), 2400, 1080);

            Assert.AreEqual(100f / 2400f, rt.anchorMin.x, 1e-5f);
            Assert.AreEqual(50f / 1080f, rt.anchorMin.y, 1e-5f);
            Assert.AreEqual(1f, rt.anchorMax.x, 1e-5f);
            Assert.AreEqual(1f, rt.anchorMax.y, 1e-5f);
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);
        }

        // ------------------------------------------------------------------
        // TC-02: StartScene CanvasScaler Consistency
        // ------------------------------------------------------------------

        [Test]
        public void StartScene_CanvasScalers_AreConsistent_ExpandAt1920x1080()
        {
            Scene scene = GetStartScene();

            foreach (string canvasName in ExpectedCanvasNames)
            {
                GameObject canvasGo = FindRootObject(scene, canvasName);
                Assert.IsNotNull(canvasGo, $"Expected root canvas '{canvasName}' in Start.unity.");

                var scaler = canvasGo.GetComponent<CanvasScaler>();
                Assert.IsNotNull(scaler, $"Canvas '{canvasName}' must have a CanvasScaler.");
                Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode, $"{canvasName} uiScaleMode");
                Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution, $"{canvasName} referenceResolution");
                Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode, $"{canvasName} screenMatchMode");
            }
        }

        [TestCase(1920, 1080, 1920f, 1080f)]
        [TestCase(1280, 720, 1920f, 1080f)]
        [TestCase(2400, 1080, 2400f, 1080f)]
        public void CanvasScaler_ExpandMode_ProducesLogicalDimensionsAtLeast1920x1080(
            int screenW, int screenH, float expectedW, float expectedH)
        {
            const float refW = 1920f;
            const float refH = 1080f;
            float scale = Mathf.Min(screenW / refW, screenH / refH);
            float logicalW = screenW / scale;
            float logicalH = screenH / scale;

            Assert.GreaterOrEqual(logicalW, refW - 0.01f);
            Assert.GreaterOrEqual(logicalH, refH - 0.01f);
            Assert.AreEqual(expectedW, logicalW, 0.1f);
            Assert.AreEqual(expectedH, logicalH, 0.1f);
        }

        // ------------------------------------------------------------------
        // TC-03: Full-Bleed Backdrops & Modal Raycast Blocking
        // ------------------------------------------------------------------

        [Test]
        public void StartScene_ModalBackdrops_SpanFullViewportAndBlockRaycasts()
        {
            Scene scene = GetStartScene();

            string[] fullBleedPaths =
            {
                "Canvas_Menu/Bg",
                "NumberAi/Bck",
                "Gameplay/Bck",
                "Gameplay/WildColorChooserPanel",
                "Gameplay/PenaltyChoicePanel",
                "Gameplay/RulesPanel",
                "Gameplay/SettingsPanel",
                "Pause/Bck",
                "EndScreen/Bck",
            };

            foreach (string path in fullBleedPaths)
            {
                Transform t = FindByPath(scene, path);
                Assert.IsNotNull(t, $"Expected full-bleed backdrop at '{path}'.");
                Assert.IsNull(t.GetComponentInParent<SafeAreaFitter>(true),
                    $"Backdrop '{path}' must be outside SafeAreaFitter so it spans 100% of ultrawide viewports.");

                var rt = t as RectTransform;
                Assert.IsNotNull(rt, $"Backdrop '{path}' must have a RectTransform.");
                Assert.AreEqual(Vector2.zero, rt.anchorMin, $"{path} anchorMin");
                Assert.AreEqual(Vector2.one, rt.anchorMax, $"{path} anchorMax");
                Assert.AreEqual(Vector2.zero, rt.offsetMin, $"{path} offsetMin");
                Assert.AreEqual(Vector2.zero, rt.offsetMax, $"{path} offsetMax");

                var img = t.GetComponent<Image>();
                Assert.IsNotNull(img, $"Backdrop '{path}' must have an Image component to block pointer raycasts.");
                Assert.IsTrue(img.raycastTarget, $"Backdrop '{path}' must have raycastTarget = true.");
            }
        }

        // ------------------------------------------------------------------
        // SafeArea Regression Guards (Zero Scale, Z Offset, Edge Anchors)
        // ------------------------------------------------------------------

        [Test]
        public void StartScene_SafeAreaAndChildren_HaveUnitScale_AndZeroZOffset()
        {
            Scene scene = GetStartScene();

            foreach (string canvasName in ExpectedCanvasNames)
            {
                GameObject canvasGo = FindRootObject(scene, canvasName);
                Assert.IsNotNull(canvasGo, $"Expected root canvas '{canvasName}'.");

                Transform safeArea = canvasGo.transform.Find("SafeArea");
                Assert.IsNotNull(safeArea, $"Canvas '{canvasName}' must contain a 'SafeArea' child.");
                Assert.IsNotNull(safeArea.GetComponent<SafeAreaFitter>(), $"'{canvasName}/SafeArea' must have SafeAreaFitter.");
                Assert.AreEqual(Vector3.one, safeArea.localScale, $"'{canvasName}/SafeArea' localScale must be (1,1,1).");
                Assert.AreEqual(0f, safeArea.localPosition.z, 0.001f, $"'{canvasName}/SafeArea' localPosition.z must be 0.");

                foreach (Transform child in safeArea)
                {
                    Assert.AreEqual(
                        Vector3.one,
                        child.localScale,
                        $"'{canvasName}/SafeArea/{child.name}' has baked non-unit scale {child.localScale}.");
                    Assert.AreEqual(
                        0f,
                        child.localPosition.z,
                        0.001f,
                        $"'{canvasName}/SafeArea/{child.name}' has non-zero localPosition.z ({child.localPosition.z}).");
                }
            }
        }

        [Test]
        public void StartScene_GameplayTopRightButtons_AndHand_UseEdgeResponsiveAnchors()
        {
            Scene scene = GetStartScene();
            string[] topRightButtons =
            {
                "Gameplay/SafeArea/PauseBtn",
                "Gameplay/SafeArea/RulesBtn",
                "Gameplay/SafeArea/MuteBtn",
                "Gameplay/SafeArea/SettingsBtn",
                "Gameplay/SafeArea/UNO_Button",
                "Gameplay/SafeArea/EndTurn_Button",
            };

            foreach (string path in topRightButtons)
            {
                var rt = FindByPath(scene, path) as RectTransform;
                Assert.IsNotNull(rt, $"Expected RectTransform at '{path}'.");
                Assert.AreEqual(1f, rt.anchorMin.x, 1e-4f, $"{path} must anchor to right edge (anchorMin.x == 1).");
                Assert.AreEqual(1f, rt.anchorMax.x, 1e-4f, $"{path} must anchor to right edge (anchorMax.x == 1).");
                Assert.AreEqual(1f, rt.anchorMin.y, 1e-4f, $"{path} must anchor to top edge (anchorMin.y == 1).");
                Assert.AreEqual(1f, rt.anchorMax.y, 1e-4f, $"{path} must anchor to top edge (anchorMax.y == 1).");

                float rightEdgeFromSafeRight = rt.anchoredPosition.x + (1f - rt.pivot.x) * rt.rect.width;
                Assert.LessOrEqual(rightEdgeFromSafeRight, 0.01f,
                    $"{path} extends past SafeArea right edge by {rightEdgeFromSafeRight}px.");
            }

            var handRt = FindByPath(scene, "Gameplay/SafeArea/Hand") as RectTransform;
            Assert.IsNotNull(handRt, "Expected Gameplay/SafeArea/Hand RectTransform.");
            Assert.AreEqual(0f, handRt.anchorMin.x, 1e-4f, "Hand must stretch horizontally (anchorMin.x == 0).");
            Assert.AreEqual(1f, handRt.anchorMax.x, 1e-4f, "Hand must stretch horizontally (anchorMax.x == 1).");

            var sortRt = FindByPath(scene, "Gameplay/SafeArea/SortHand_Button") as RectTransform;
            Assert.IsNotNull(sortRt, "Expected SortHand_Button.");
            Assert.AreEqual(1f, sortRt.anchorMin.x, 1e-4f, "SortHand_Button must anchor to right edge.");
            Assert.AreEqual(0f, sortRt.anchorMin.y, 1e-4f, "SortHand_Button must anchor to bottom edge.");

            var handLabelRt = FindByPath(scene, "Gameplay/SafeArea/HandTrayLabel") as RectTransform;
            Assert.IsNotNull(handLabelRt, "Expected HandTrayLabel.");
            Assert.AreEqual(0f, handLabelRt.anchorMin.x, 1e-4f, "HandTrayLabel must anchor to left edge.");
            Assert.AreEqual(0f, handLabelRt.anchorMin.y, 1e-4f, "HandTrayLabel must anchor to bottom edge.");
        }

        [Test]
        public void StartScene_HandContent_StartsAtZeroScrollOffset()
        {
            Scene scene = GetStartScene();
            UIManager uiManager = FindComponentInScene<UIManager>(scene);
            Assert.IsNotNull(uiManager, "Expected UIManager in Start.unity.");

            var so = new SerializedObject(uiManager);
            var prop = so.FindProperty("playerHandContentHolder");
            Assert.IsNotNull(prop);
            var contentTransform = prop.objectReferenceValue as RectTransform;
            Assert.IsNotNull(contentTransform, "UIManager.playerHandContentHolder must be assigned.");
            Assert.AreEqual(
                Vector2.zero,
                contentTransform.anchoredPosition,
                "Hand Content anchoredPosition should be (0,0) in saved scene (no stale scroll offset).");
        }

        [Test]
        public void StartScene_PersistentButtonListeners_HaveValidTargets()
        {
            Scene scene = GetStartScene();
            int checkedListeners = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    int count = button.onClick.GetPersistentEventCount();
                    for (int i = 0; i < count; i++)
                    {
                        Object target = button.onClick.GetPersistentTarget(i);
                        string methodName = button.onClick.GetPersistentMethodName(i);
                        Assert.IsNotNull(target, $"Button '{button.name}' listener {i} has null target.");
                        Assert.IsFalse(string.IsNullOrEmpty(methodName), $"Button '{button.name}' listener {i} has empty method name.");
                        checkedListeners++;
                    }
                }
            }

            Assert.Greater(checkedListeners, 0, "Expected at least one persistent Button.onClick binding in Start.unity.");
        }

        private static Transform FindByPath(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            if (parts.Length == 0) return null;

            GameObject root = FindRootObject(scene, parts[0]);
            if (root == null) return null;

            Transform current = root.transform;
            for (int i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                if (current == null) return null;
            }
            return current;
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T comp = root.GetComponentInChildren<T>(true);
                if (comp != null) return comp;
            }
            return null;
        }

        private static void SetPrivateBool(object target, string fieldName, bool value)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(fi, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            fi.SetValue(target, value);
        }
    }
}
