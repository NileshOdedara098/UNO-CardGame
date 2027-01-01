using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UNOCardGame.Tests.PlayMode
{
    public class PlayModeSmokeTests
    {
        private readonly List<string> runtimeErrors = new List<string>();
        private bool prevIgnoreFailingMessages;

        [SetUp]
        public void SetUp()
        {
            runtimeErrors.Clear();
            prevIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLogMessage;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessage;
            LogAssert.ignoreFailingMessages = prevIgnoreFailingMessages;
            Time.timeScale = 1f;

            Assert.IsEmpty(runtimeErrors, "Runtime errors logged:\n" + string.Join("\n", runtimeErrors));
        }

        private void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                runtimeErrors.Add($"[{type}] {condition}\n{stackTrace}");
            }
        }

        private IEnumerator LoadStartSceneAndWait()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Start", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Failed to start loading Start scene.");
            while (!load.isDone)
            {
                yield return null;
            }

            // Allow Awake/Start/first layout pass to settle.
            yield return null;
            yield return null;
        }

        private static Canvas FindCanvas(string path)
        {
            GameObject go = GameObject.Find(path);
            Assert.IsNotNull(go, $"Missing scene object '{path}'.");
            Canvas canvas = go.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, $"Missing Canvas on '{path}'.");
            return canvas;
        }

        private static Button FindButton(string path)
        {
            GameObject go = GameObject.Find(path);
            Assert.IsNotNull(go, $"Missing button object '{path}'.");
            Button btn = go.GetComponent<Button>();
            Assert.IsNotNull(btn, $"Missing Button component on '{path}'.");
            return btn;
        }

        [UnityTest]
        public IEnumerator StartScene_MenuToSetupToGameplay_TransitionsCleanlyWithoutErrors()
        {
            yield return LoadStartSceneAndWait();

            Canvas menuCanvas = FindCanvas("/Canvas_Menu");
            Canvas setupCanvas = FindCanvas("/NumberAi");
            Canvas gameplayCanvas = FindCanvas("/Gameplay");
            Canvas pauseCanvas = FindCanvas("/Pause");
            Canvas endCanvas = FindCanvas("/EndScreen");

            Assert.IsTrue(menuCanvas.enabled, "Main menu canvas should be enabled on boot.");
            Assert.IsFalse(setupCanvas.enabled, "Setup canvas should start hidden.");
            Assert.IsFalse(gameplayCanvas.enabled, "Gameplay canvas should start hidden.");
            Assert.IsFalse(pauseCanvas.enabled, "Pause canvas should start hidden.");
            Assert.IsFalse(endCanvas.enabled, "EndScreen canvas should start hidden.");

            // Open Setup lobby
            FindButton("/Canvas_Menu/SafeArea/Play").onClick.Invoke();
            yield return null;
            Assert.IsFalse(menuCanvas.enabled, "Main menu should hide after clicking Play.");
            Assert.IsTrue(setupCanvas.enabled, "Setup canvas should show after clicking Play.");

            // Start match
            FindButton("/NumberAi/SafeArea/LobbyPanel/Go").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsFalse(setupCanvas.enabled, "Setup canvas should hide after clicking Go.");
            Assert.IsTrue(gameplayCanvas.enabled, "Gameplay canvas should enable after starting match.");

            // Open & close Rules modal (Transform.Find locates inactive children)
            Transform rulesTf = gameplayCanvas.transform.Find("RulesPanel");
            Assert.IsNotNull(rulesTf, "Missing /Gameplay/RulesPanel.");
            GameObject rulesPanel = rulesTf.gameObject;
            Assert.IsFalse(rulesPanel.activeSelf, "RulesPanel should start closed.");

            FindButton("/Gameplay/SafeArea/RulesBtn").onClick.Invoke();
            yield return null;
            Assert.IsTrue(rulesPanel.activeSelf, "RulesPanel should open when RulesBtn is clicked.");

            Transform closeBtnTf = rulesPanel.transform.Find("DialogCard/CloseBtn");
            Assert.IsNotNull(closeBtnTf, "Missing /Gameplay/RulesPanel/DialogCard/CloseBtn.");
            Button closeBtn = closeBtnTf.GetComponent<Button>();
            Assert.IsNotNull(closeBtn, "Missing Button on /Gameplay/RulesPanel/DialogCard/CloseBtn.");
            closeBtn.onClick.Invoke();
            yield return null;
            Assert.IsFalse(rulesPanel.activeSelf, "RulesPanel should close when CloseBtn is clicked.");

            // Pause & Resume
            FindButton("/Gameplay/SafeArea/PauseBtn").onClick.Invoke();
            yield return null;
            Assert.IsTrue(pauseCanvas.enabled, "Pause canvas should enable when PauseBtn is clicked.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Time.timeScale should be 0 while paused.");

            FindButton("/Pause/SafeArea/PauseLobbyCard/Resume").onClick.Invoke();
            yield return null;
            Assert.IsFalse(pauseCanvas.enabled, "Pause canvas should hide on Resume.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale should restore to 1 on Resume.");

            // Return Home cleanly
            FindButton("/Gameplay/SafeArea/PauseBtn").onClick.Invoke();
            yield return null;
            FindButton("/Pause/SafeArea/PauseLobbyCard/Home").onClick.Invoke();
            yield return null;
            Assert.IsTrue(menuCanvas.enabled, "Main menu should restore when returning Home.");
            Assert.IsFalse(gameplayCanvas.enabled, "Gameplay canvas should disable when returning Home.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale should remain 1 after returning Home.");
        }

        [UnityTest]
        public IEnumerator StartScene_CanvasScalerAndMainButtons_StayWithinReferenceBounds()
        {
            yield return LoadStartSceneAndWait();

            Canvas menuCanvas = FindCanvas("/Canvas_Menu");
            CanvasScaler scaler = menuCanvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler, "Canvas_Menu must have a CanvasScaler.");
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(1920f, scaler.referenceResolution.x, 0.1f);
            Assert.AreEqual(1080f, scaler.referenceResolution.y, 0.1f);

            RectTransform menuRect = menuCanvas.GetComponent<RectTransform>();
            Button playBtn = FindButton("/Canvas_Menu/SafeArea/Play");
            Button exitBtn = FindButton("/Canvas_Menu/SafeArea/Exit");

            if (!Application.isEditor)
            {
                (int width, int height)[] resolutions = { (1920, 1080), (1280, 720) };
                foreach ((int width, int height) in resolutions)
                {
                    Screen.SetResolution(width, height, false);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    AssertRectInsideParent(menuRect, playBtn.GetComponent<RectTransform>(), $"Play @ {width}x{height}");
                    AssertRectInsideParent(menuRect, exitBtn.GetComponent<RectTransform>(), $"Exit @ {width}x{height}");
                }
            }
            else
            {
                Canvas.ForceUpdateCanvases();
                AssertRectInsideParent(menuRect, playBtn.GetComponent<RectTransform>(), "Play @ EditorViewport");
                AssertRectInsideParent(menuRect, exitBtn.GetComponent<RectTransform>(), "Exit @ EditorViewport");
            }
        }

        private static void AssertRectInsideParent(RectTransform parent, RectTransform child, string label)
        {
            Vector3[] parentCorners = new Vector3[4];
            Vector3[] childCorners = new Vector3[4];
            parent.GetWorldCorners(parentCorners);
            child.GetWorldCorners(childCorners);

            const float eps = 1.5f;
            Assert.GreaterOrEqual(childCorners[0].x, parentCorners[0].x - eps, $"{label} clipped on left");
            Assert.GreaterOrEqual(childCorners[0].y, parentCorners[0].y - eps, $"{label} clipped on bottom");
            Assert.LessOrEqual(childCorners[2].x, parentCorners[2].x + eps, $"{label} clipped on right");
            Assert.LessOrEqual(childCorners[2].y, parentCorners[2].y + eps, $"{label} clipped on top");
        }
    }
}
