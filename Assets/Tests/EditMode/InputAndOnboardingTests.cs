using System;
using System.Reflection;
using NUnit.Framework;
using SoulRequiem.Core;
using SoulRequiem.Gameplay;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// GameInput key labels / text tokens (used by every tutorial screen and hint) and the Onboarding memory (one-time tutorial tips,
    /// PlayerPrefs "onboard_seen"). The player's real PlayerPrefs value is saved before and restored after each test.
    /// </summary>
    public class InputAndOnboardingTests
    {
        private const string OnboardKey = "onboard_seen";
        private bool hadKey;
        private string savedValue;

        [SetUp]
        public void SetUp()
        {
            hadKey = PlayerPrefs.HasKey(OnboardKey);
            savedValue = PlayerPrefs.GetString(OnboardKey, "");
            ResetOnboardingCache();
        }

        [TearDown]
        public void TearDown()
        {
            if (hadKey) PlayerPrefs.SetString(OnboardKey, savedValue); else PlayerPrefs.DeleteKey(OnboardKey);
            PlayerPrefs.Save();
            ResetOnboardingCache();
        }

        /// <summary>Onboarding caches the parsed PlayerPrefs value; drop it so the next read sees what the test wrote.</summary>
        private static void ResetOnboardingCache()
        {
            var f = typeof(Onboarding).GetField("seen", BindingFlags.NonPublic | BindingFlags.Static);
            if (f != null) f.SetValue(null, null);
        }

        [Test]
        public void Every_action_has_a_key_label()
        {
            foreach (GameAction a in Enum.GetValues(typeof(GameAction)))
                Assert.IsFalse(string.IsNullOrEmpty(GameInput.Label(a)), a.ToString());
        }

        [Test]
        public void Key_tokens_are_expanded_in_text()
        {
            Assert.AreEqual("WASD", GameInput.ExpandKeys("{move}"));
            StringAssert.Contains("Left Click", GameInput.ExpandKeys("Strike with {attack}"));
            StringAssert.DoesNotContain("{mantras}", GameInput.ExpandKeys("Open {mantras}"));
        }

        [Test]
        public void Unknown_tokens_and_plain_text_stay_as_they_are()
        {
            Assert.AreEqual("{nope}", GameInput.ExpandKeys("{nope}"));
            Assert.AreEqual("no tokens here", GameInput.ExpandKeys("no tokens here"));
        }

        [Test]
        public void Onboarding_remembers_marks_and_forgets_on_new_game()
        {
            Onboarding.ResetAll();
            Assert.IsFalse(Onboarding.Seen("seen_m:test_skill"));
            Onboarding.Mark("seen_m:test_skill");
            Assert.IsTrue(Onboarding.Seen("seen_m:test_skill"));
            ResetOnboardingCache();                                       // a new session reads it back from PlayerPrefs
            Assert.IsTrue(Onboarding.Seen("seen_m:test_skill"));
            Onboarding.ResetAll();
            Assert.IsFalse(Onboarding.Seen("seen_m:test_skill"));
        }

        [Test]
        public void Baseline_only_applies_to_a_profile_without_onboarding_data()
        {
            PlayerPrefs.DeleteKey(OnboardKey);
            ResetOnboardingCache();
            Onboarding.Baseline(new[] { "seen_m:old_skill" });
            Assert.IsTrue(Onboarding.Seen("seen_m:old_skill"));
            Onboarding.Baseline(new[] { "seen_m:later_skill" });       // key exists now -> ignored
            Assert.IsFalse(Onboarding.Seen("seen_m:later_skill"));
        }
    }
}
