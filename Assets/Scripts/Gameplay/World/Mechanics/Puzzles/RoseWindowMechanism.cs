using UnityEngine;
using SoulRequiem.Core;

namespace SoulRequiem.Gameplay
{
    /// <summary>
    /// rosewindow - rose window (chapel): press T -> a `grid` x `grid` panel of glass panes cut from picture `picture` (hidden object
    /// picpal_&lt;name&gt;), drawn by UI/MechanismPanelView.BuildRoseWindow. Starting angles `start` = one number per pane, row by row from the
    /// top-left ("1,2,3,1" = number of clockwise 90° turns); missing entries get a fixed scramble. Click a pane to rotate it (right click
    /// rotates back). All panes at 0 -> flag `sets`, text `solved_hint`, picture `truth` fades in. Still viewable after solving.
    /// Panes already in place glow gold only once the player has made `assist_after` turns (0 = always) - with many panes the glow would
    /// otherwise turn the puzzle into clicking until it lights up; reading the lead lines is the puzzle, the glow is the safety net.
    /// Line under the title: `hint` while unsolved, `text` once solved.
    /// </summary>
    public sealed class RoseWindowMechanism : Mechanism
    {
        private int[] wheels = new int[4];

        public override string DefaultVerb => "Examine";
        public override bool Clue => true;
        public override bool Usable => true;

        public float SolvedAt { get; private set; } = -1f;
        public string Subtitle => TextUtil.Clean(Done ? Str("text", "") : Str("hint", ""));
        public int Rotation(int i) => i >= 0 && i < wheels.Length ? wheels[i] : 0;
        /// <summary>Panes per side (2..6).</summary>
        public int Grid { get; private set; } = 2;
        /// <summary>Turns made so far (this visit to the map) - unlocks the in-place glow after `assist_after`.</summary>
        public int Turns { get; private set; }
        public bool Assist => Turns >= Mathf.Max(0, Int("assist_after", 0));

        public override void Init()
        {
            Grid = Mathf.Clamp(Int("grid", 2), 2, 6);
            wheels = new int[Grid * Grid];
            var st = Str("start", "1,2,3,1").Split(',');
            for (int i = 0; i < wheels.Length; i++)
                wheels[i] = i < st.Length && int.TryParse(st[i].Trim(), out int sv) ? ((sv % 4) + 4) % 4 : (i * 7 + 3) % 4;
        }

        public override bool KeepPanelOpen(Vector2 playerPos) => DistanceTo(playerPos) <= MapMechanics.CloseRange;

        public override void Use()
        {
            if (PanelIsOpen) { MechanismPanels.Close(); return; }
            MechanismPanels.Open(new RoseWindowPanel
            {
                Owner = this, Window = this,
                Title = TextUtil.Clean(Str("title", "The Rose Window")),
                Picture = Ctx.Picture(Str("picture", "-")),
                Truth = Ctx.Picture(Str("truth", "-")),
            });
        }

        public void Rotate(int i, bool clockwise)
        {
            if (Done || i < 0 || i >= wheels.Length) return;
            wheels[i] = (wheels[i] + (clockwise ? 1 : 3)) % 4;
            Turns++;
            foreach (var v in wheels) if (v != 0) return;
            Done = true;
            SolvedAt = Time.unscaledTime;
            SfxHooks.MechanismEvent(this, "solved", "puzzle_solved"); // sound
            Ctx.Flags.Set(Str("sets", Name));
            Hints.Show(Str("solved_hint", "The altar grinds aside. Stairs lead down beneath the chapel."), 5f);
            MechanismPanels.MarkDirty();
        }
    }
}
