using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SoulRequiem.Core;

namespace SoulRequiem.Gameplay
{
    /// <summary>
    /// ONBOARDING MEMORY - one-time teaching moments that follow the player across maps (world flags belong to one map group, these do not).
    /// Ids live in PlayerPrefs "onboard_seen" (comma list). New Game clears them (TitleScreen) so a new playthrough teaches again.
    ///   "seen_m:&lt;skill&gt;" / "seen_s:&lt;set&gt;" / "seen_p:&lt;flag&gt;" - entry viewed in the Mantra panel (RequiemMenus.Rest: NEW chip, tab dot, coach strip)
    ///   "card_m:&lt;skill&gt;" - MANTRAS [L] screen shown for that mantra (OnboardingCoach).
    /// </summary>
    public static class Onboarding
    {
        private const string Key = "onboard_seen";
        private static HashSet<string> seen;

        private static HashSet<string> Set
        {
            get
            {
                if (seen != null) return seen;
                seen = new HashSet<string>();
                foreach (var s in PlayerPrefs.GetString(Key, "").Split(',')) if (s.Length > 0) seen.Add(s);
                return seen;
            }
        }

        public static bool Seen(string id) => Set.Contains(id);

        public static void Mark(string id)
        {
            if (string.IsNullOrEmpty(id) || !Set.Add(id)) return;
            Store();
        }

        /// <summary>New Game (TitleScreen): forget everything so the new playthrough is taught again.</summary>
        public static void ResetAll()
        {
            seen = new HashSet<string>();
            Store();
        }

        /// <summary>First run of this system on a profile that already has progress (no key stored yet): what the player owns now counts as
        /// already known, so an old save does not open on a wall of NEW chips and cards. Called by OnboardingCoach.Start.</summary>
        public static void Baseline(IEnumerable<string> ids)
        {
            if (PlayerPrefs.HasKey(Key)) return;
            foreach (var i in ids) Set.Add(i);
            Store();
        }

        /// <summary>Raised when the MANTRAS [L] tutorial screen is answered; RequiemMenus opens the Mantra panel (UI cannot be called from Gameplay).</summary>
        public static event System.Action MantrasRequested;
        public static void RequestMantras() => MantrasRequested?.Invoke();

        private static void Store()
        {
            PlayerPrefs.SetString(Key, string.Join(",", Set));
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// NEW MANTRA lesson on EVERY map (added by MapEncounterDirector.EnsureMechanics). A mantra / set learned outside the rest gift (chests,
    /// books, boss relics) and NOT auto-attuned -> once things are calm (no scene, menu, dialogue line or other tutorial screen), the blocking
    /// tutorial screen MANTRAS [L] (TutorialPrompt.Run - same as ATTACK / DODGE). Pressing L opens the Mantra panel on the new entry
    /// (Onboarding.RequestMantras -> RequiemMenus), where the drag-to-socket lesson takes over (RequiemMenus.Rest MANTRA COACHING).
    /// Once per mantra per playthrough (Onboarding "card_m:"), the Brookside rest gift included.
    /// </summary>
    public class OnboardingCoach : MonoBehaviour
    {
        private PlayerLoadout loadout;
        private readonly HashSet<SkillDefinition> known = new HashSet<SkillDefinition>();
        private readonly Queue<SkillDefinition> fresh = new Queue<SkillDefinition>();
        private bool busy;

        private IEnumerator Start()
        {
            yield return null;             // MapEncounterDirector restored the save / carried loadout and applied the scroll locks
            yield return null;
            yield return null;
            var dir = MapEncounterDirector.Instance;
            if (dir == null || dir.Player == null) yield break;
            loadout = dir.Player.GetComponent<PlayerLoadout>();
            if (loadout == null) yield break;
            foreach (var s in loadout.owned) if (s != null) known.Add(s);
            Onboarding.Baseline(BaselineIds(dir));
            loadout.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            if (loadout != null) loadout.Changed -= OnChanged;
        }

        private IEnumerable<string> BaselineIds(MapEncounterDirector dir)
        {
            foreach (var s in loadout.owned)
            {
                if (s == null) continue;
                yield return "card_m:" + s.id;
                yield return PlayerLoadout.InSet(s) ? "seen_s:" + s.setId : "seen_m:" + s.id;
            }
            if (dir.Flags != null) foreach (var p in PassiveCatalog.Learned(dir.Flags)) yield return "seen_p:" + p.flag;
        }

        private void OnChanged()
        {
            foreach (var s in loadout.owned)
                if (s != null && known.Add(s) && !Onboarding.Seen("card_m:" + s.id)) fresh.Enqueue(s);
        }

        // never mid-fight either: the MANTRAS [L] screen freezes the game
        private static bool Calm => !CutsceneState.Active && !TutorialPrompt.Active && !GameInput.MenuOpen && !GameInput.Blocked
                                    && !DialogueBox.Active && !StoryScenes.Busy && !Subtitles.Visible
                                    && !(MapEncounterDirector.Instance != null && MapEncounterDirector.Instance.InCombat);

        private void Update()
        {
            if (loadout == null || busy || !Calm) return;
            while (fresh.Count > 0)
            {
                var s = fresh.Dequeue();
                if (s == null || Onboarding.Seen("card_m:" + s.id)) continue;
                StartCoroutine(NewMantra(s));
                return;
            }
        }

        private IEnumerator NewMantra(SkillDefinition s)
        {
            busy = true;
            bool set = PlayerLoadout.InSet(s);
            if (set) foreach (var m in PlayerLoadout.SetOf(s)) Onboarding.Mark("card_m:" + m.id);
            else Onboarding.Mark("card_m:" + s.id);
            if (System.Array.IndexOf(loadout.slots, s) >= 0) { busy = false; yield break; }   // auto-attuned (skill books): the NEW chip in the panel is enough
            yield return new WaitForSeconds(0.5f);                       // a beat after the pickup line
            float giveUp = Time.time + 10f;
            while (!Calm && Time.time < giveUp) yield return null;
            var combat = loadout.GetComponent<PlayerCombat>();
            if (Calm && combat != null && !(combat.GetComponent<Health>() is Health h && h.IsDead))
            {
                string name = set ? PlayerLoadout.SetName(s) : s.displayName;
                yield return TutorialPrompt.Run(combat, GameAction.Mantras, "MANTRAS", GameInput.Label(GameAction.Mantras),
                    set ? $"New mantra set: {name}. Open your mantras to attune it." : $"New mantra: {name}. Open your mantras to attune it.", Vector2.zero);
                Onboarding.RequestMantras();
            }
            busy = false;
        }
    }
}
