using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class Uno005AudioSettingsTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private bool hadOriginalMute;
        private int originalMute;
        private bool hadOriginalVol;
        private float originalVol;

        [SetUp]
        public void SetUp()
        {
            hadOriginalMute = PlayerPrefs.HasKey(AudioManager.MutePrefKey);
            originalMute = hadOriginalMute ? PlayerPrefs.GetInt(AudioManager.MutePrefKey, 0) : 0;
            hadOriginalVol = PlayerPrefs.HasKey(AudioManager.SfxVolumePrefKey);
            originalVol = hadOriginalVol ? PlayerPrefs.GetFloat(AudioManager.SfxVolumePrefKey, 1f) : 1f;

            PlayerPrefs.DeleteKey(AudioManager.MutePrefKey);
            PlayerPrefs.DeleteKey(AudioManager.SfxVolumePrefKey);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            if (hadOriginalMute) PlayerPrefs.SetInt(AudioManager.MutePrefKey, originalMute);
            else PlayerPrefs.DeleteKey(AudioManager.MutePrefKey);

            if (hadOriginalVol) PlayerPrefs.SetFloat(AudioManager.SfxVolumePrefKey, originalVol);
            else PlayerPrefs.DeleteKey(AudioManager.SfxVolumePrefKey);

            PlayerPrefs.Save();
            Time.timeScale = 1f;
            typeof(AudioManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
        }

        private AudioManager CreateAudioManager()
        {
            var go = new GameObject("TestAudioManager_Uno005");
            createdObjects.Add(go);
            var audio = go.AddComponent<AudioManager>();
            audio.EnsureInitialized();
            return audio;
        }

        private UIManager CreateUIManager(out GameObject settingsPanel, out Slider slider, out TMP_Text percentText)
        {
            var uiGo = new GameObject("TestUIManager_Uno005");
            createdObjects.Add(uiGo);
            var ui = uiGo.AddComponent<UIManager>();

            settingsPanel = new GameObject("SettingsPanel");
            createdObjects.Add(settingsPanel);
            settingsPanel.SetActive(false);

            var sliderGo = new GameObject("SfxVolumeSlider");
            createdObjects.Add(sliderGo);
            slider = sliderGo.AddComponent<Slider>();

            var textGo = new GameObject("SfxVolumePercentText");
            createdObjects.Add(textGo);
            percentText = textGo.AddComponent<TextMeshProUGUI>();

            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(UIManager).GetField("settingsPanel", flags)?.SetValue(ui, settingsPanel);
            typeof(UIManager).GetField("sfxVolumeSlider", flags)?.SetValue(ui, slider);
            typeof(UIManager).GetField("sfxVolumePercentText", flags)?.SetValue(ui, percentText);

            return ui;
        }

        [Test]
        public void AudioManager_DefaultsToFullVolumeAndUnmuted()
        {
            var audio = CreateAudioManager();
            Assert.AreEqual(1f, audio.SfxVolume, 0.0001f);
            Assert.IsFalse(audio.IsMuted);
            Assert.AreEqual(1f, audio.GetComponent<AudioSource>().volume, 0.0001f);
        }

        [Test]
        public void AudioManager_SetSfxVolume_PersistsAcrossReload()
        {
            var first = CreateAudioManager();
            first.SetSfxVolume(0.4f);

            var second = CreateAudioManager();
            Assert.AreEqual(0.4f, second.SfxVolume, 0.0001f);
            Assert.AreEqual(0.4f, second.GetComponent<AudioSource>().volume, 0.0001f);
        }

        [TestCase(-1f, 0f)]
        [TestCase(5f, 1f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(0.65f, 0.65f)]
        public void AudioManager_SetSfxVolume_ClampsInvalidAndOutOfRangeValues(float input, float expected)
        {
            var audio = CreateAudioManager();
            audio.SetSfxVolume(input);
            Assert.AreEqual(expected, audio.SfxVolume, 0.0001f);
            Assert.AreEqual(expected, audio.GetComponent<AudioSource>().volume, 0.0001f);
        }

        [Test]
        public void AudioManager_MuteAndUnmute_PreservesSavedSfxVolume()
        {
            var audio = CreateAudioManager();
            audio.SetSfxVolume(0.35f);
            audio.SetMuted(true);
            Assert.IsTrue(audio.IsMuted);

            // Updating volume while muted must keep IsMuted == true.
            audio.SetSfxVolume(0.55f, saveImmediately: false);
            Assert.IsTrue(audio.IsMuted);
            Assert.AreEqual(0.55f, audio.SfxVolume, 0.0001f);

            audio.SetMuted(false);
            Assert.IsFalse(audio.IsMuted);
            Assert.AreEqual(0.55f, audio.GetComponent<AudioSource>().volume, 0.0001f);
        }

        [Test]
        public void UIManager_SettingsModal_BlocksStateAndSyncsSliderAndLabel()
        {
            var ui = CreateUIManager(out var settingsPanel, out var slider, out var percentText);

            Assert.IsFalse(ui.IsSettingsOpen());
            Assert.IsFalse(ui.IsBlockingModalOpen());

            ui.OnOpenSettingsClicked();
            Assert.IsTrue(ui.IsSettingsOpen());
            Assert.IsTrue(ui.IsBlockingModalOpen());
            Assert.IsTrue(settingsPanel.activeSelf);

            ui.OnSfxVolumeSliderChanged(0.75f);
            Assert.AreEqual("75%", percentText.text);

            ui.RefreshAudioSettingsUI();
            Assert.AreEqual(0.75f, slider.value, 0.0001f);
            Assert.AreEqual("75%", percentText.text);

            ui.OnCloseSettingsClicked();
            Assert.IsFalse(ui.IsSettingsOpen());
            Assert.IsFalse(ui.IsBlockingModalOpen());
        }
    }
}
