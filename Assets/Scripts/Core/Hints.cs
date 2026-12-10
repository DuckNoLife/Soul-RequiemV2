using System;
using UnityEngine;

namespace SoulRequiem.Core
{
    /// <summary>
    /// In-game notices. The old centre HINT LINE is gone by design: <see cref="Show"/> no longer displays anything,
    /// so flavour lines ("The lever grinds down.", "The gate is open", area titles...) stay silent wherever they are called.
    /// Lines the player NEEDS (boss mechanics, locked doors, empty flasks, tutorials, what an item does) use <see cref="Say"/>:
    /// Ren speaks them in the bottom dialogue box. Core cannot see the player, so Say raises <see cref="Spoken"/> and
    /// Gameplay (KeyRing.HookSpokenHints) forwards the line to KeyRing.Say -> SpeechBubble / Subtitles.
    ///   Hints.Say("Out of potions!", 1.5f);   — key tokens {roll}, {heal}... are replaced (GameInput.ExpandKeys).
    /// Text / Until / Visible stay for the HUD, which therefore draws nothing. MapEncounterDirector calls Clear on scene start.
    /// </summary>
    public static class Hints
    {
        private const float CharsPerSecond = 16f;

        /// <summary>Text of the centre hint line - always "" now (kept so the HUD code compiles unchanged).</summary>
        public static string Text { get; private set; } = "";
        /// <summary>Time.time at which the hint expires (unused while the centre line is off).</summary>
        public static float Until { get; private set; }
        public static bool Visible => !string.IsNullOrEmpty(Text) && Time.time < Until;

        /// <summary>A line Ren should say: (text with keys expanded, seconds on screen). Subscribed by Gameplay.</summary>
        public static event Action<string, float> Spoken;

        /// <summary>Former centre hint line: intentionally shows nothing (flavour / notice text is no longer displayed).</summary>
        public static void Show(string text, float seconds) { }

        /// <summary>Gameplay-relevant line, spoken by Ren in the dialogue box. Long text stays longer (~16 characters / second).</summary>
        public static void Say(string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            string line = GameInput.ExpandKeys(text);
            Spoken?.Invoke(line, Mathf.Max(seconds, line.Length / CharsPerSecond));
        }

        public static void Clear()
        {
            Text = "";
            Until = 0f;
        }
    }
}
