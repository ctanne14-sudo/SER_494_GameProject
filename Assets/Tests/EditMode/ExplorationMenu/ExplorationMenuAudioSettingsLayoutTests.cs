using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace SER494.Gameplay.ExplorationMenu.Tests
{
    public sealed class ExplorationMenuAudioSettingsLayoutTests
    {
        [Test]
        public void ExplorationMenu_ContainsSettingsPageAndAudioSliders()
        {
            VisualTreeAsset layout = Resources.Load<VisualTreeAsset>(
                "ExplorationMenu/ExplorationMenu");

            Assert.That(layout, Is.Not.Null);

            VisualElement root = layout.CloneTree();
            Assert.That(root.Q<Button>("settingsButton"), Is.Not.Null);
            Button abandonButton = root.Q<Button>("abandonAdventureButton");
            Assert.That(abandonButton, Is.Not.Null);
            Assert.That(abandonButton.ClassListContains("danger-button"), Is.True);

            VisualElement standardContent = root.Q<VisualElement>("standardContentShell");
            VisualElement settingsContent = root.Q<VisualElement>("settingsContent");
            Assert.That(standardContent, Is.Not.Null);
            Assert.That(settingsContent, Is.Not.Null);
            Assert.That(settingsContent.ClassListContains("settings-content"), Is.True);

            AssertVolumeSlider(root, "masterVolumeSlider");
            AssertVolumeSlider(root, "musicVolumeSlider");
            AssertVolumeSlider(root, "sfxVolumeSlider");
        }

        private static void AssertVolumeSlider(VisualElement root, string sliderName)
        {
            Slider slider = root.Q<Slider>(sliderName);
            Assert.That(slider, Is.Not.Null, $"Missing {sliderName}.");
            Assert.That(slider.lowValue, Is.EqualTo(0f));
            Assert.That(slider.highValue, Is.EqualTo(1f));
            Assert.That(slider.ClassListContains("in-game-settings-slider"), Is.True);
        }
    }
}
