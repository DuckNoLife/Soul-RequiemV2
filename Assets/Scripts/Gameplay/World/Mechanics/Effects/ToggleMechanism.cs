using System.Collections;
using UnityEngine;

namespace SoulRequiem.Gameplay
{
    /// <summary>
    /// toggle - once flag `when` is set: fade out then hide tile layers `hide_layers`, fade in tile layers `show_layers`
    /// (hidden from the start, e.g. a stone path rising out of the lava), hide objects `hide_objects`, show objects `show_objects`.
    /// Layer / object names are comma-separated. Init hides `show_layers` / `show_objects`; OnFlagsChanged (also called right after
    /// Init by MapMechanics, so a loaded save with the flag set restores the end state) runs the change once.
    /// Pair with a gate (`unlock_when` = same flag) when the shown layer must also become walkable.
    /// </summary>
    public sealed class ToggleMechanism : Mechanism
    {
        private const float FadeSeconds = 2.5f;

        public override void Init()
        {
            Ctx.Show(Str("show_objects", ""), false);
            foreach (var ln in Names("show_layers"))
            {
                var t = Ctx.FindMapChild(ln);
                if (t == null) { Debug.LogWarning("[MapMechanics] Layer not found " + ln); continue; }
                t.gameObject.SetActive(false);
            }
        }

        public override void OnFlagsChanged()
        {
            if (Done || !Ctx.Flags.HasAll(Str("when", "-"))) return;
            Done = true;
            SfxHooks.Toggled(this);   // sound
            foreach (var ln in Names("hide_layers")) Ctx.Run(FadeLayer(ln, false));
            foreach (var ln in Names("show_layers")) Ctx.Run(FadeLayer(ln, true));
            Ctx.Show(Str("hide_objects", ""), false);
            Ctx.Show(Str("show_objects", ""), true);
        }

        /// <summary>Comma-separated names of a property, trimmed, empty entries skipped.</summary>
        private System.Collections.Generic.IEnumerable<string> Names(string prop)
        {
            foreach (var n in Str(prop, "").Split(','))
                if (!string.IsNullOrWhiteSpace(n)) yield return n.Trim();
        }

        /// <summary>Fade every Tilemap of a map layer in (show = true: activate, alpha 0 -> 1) or out (alpha 1 -> 0, then deactivate).</summary>
        private IEnumerator FadeLayer(string layerName, bool show)
        {
            var t = Ctx.FindMapChild(layerName);
            if (t == null) { Debug.LogWarning("[MapMechanics] Layer not found " + layerName); yield break; }
            var maps = t.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true);
            if (show)
            {
                foreach (var tm in maps) { var c = tm.color; c.a = 0f; tm.color = c; }
                t.gameObject.SetActive(true);
            }
            float t0 = 0f;
            while (t0 < FadeSeconds)
            {
                t0 += Time.deltaTime;
                float a = Mathf.Clamp01(t0 / FadeSeconds);
                foreach (var tm in maps) { var c = tm.color; c.a = show ? a : 1f - a; tm.color = c; }
                yield return null;
            }
            if (!show) t.gameObject.SetActive(false);
        }
    }
}
