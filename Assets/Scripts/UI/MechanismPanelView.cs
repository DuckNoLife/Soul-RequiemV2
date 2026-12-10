using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SoulRequiem.Core;
using SoulRequiem.Gameplay;

namespace SoulRequiem.UI
{
    /// <summary>
    /// Draws a mechanism's centre-screen panel (UI Toolkit, same stone frame as the menus): note page, cipher lock, rose window.
    /// Data comes from <see cref="MechanismPanels.Current"/> (Gameplay assembly); clicks call back into the model.
    /// Fully rebuilt when <see cref="MechanismPanels.Version"/> changes (open / close / solved).
    /// Sized against the 1920x1080 reference frame (like the HUD).
    /// </summary>
    public class MechanismPanelView : MonoBehaviour
    {
        private static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI" };
        private static readonly Color Gold = new Color(1f, 0.85f, 0.45f, 0.55f);

        private VisualElement layer;
        private int shownVersion = -1;

        // parts updated without a rebuild
        private readonly List<VisualElement> wheelGlyphs = new List<VisualElement>();
        private readonly List<VisualElement> paneQuads = new List<VisualElement>();
        private readonly List<float> paneAngles = new List<float>();     // shown angle per pane, accumulated so a turn never spins the long way round
        private VisualElement truthImage;
        private RoseWindowPanel rose;
        private Texture2D upArrow, downArrow;

        private void Start()
        {
            var ui = RequiemUI.Instance;
            if (ui == null) { enabled = false; return; }
            layer = new VisualElement { pickingMode = PickingMode.Position };
            layer.AddToClassList("sr-layer");
            layer.AddToClassList("sr-fill");
            layer.AddToClassList("sr-center-box");
            layer.style.display = DisplayStyle.None;
            int idx = ui.Root.IndexOf(ui.Menu);                     // below the Pause menu, above the HUD
            ui.Root.Insert(idx < 0 ? ui.Root.childCount : idx, layer);
        }

        private void Update()
        {
            if (layer == null) return;
            if (MechanismPanels.Version != shownVersion) Rebuild();
            if (rose != null && truthImage != null && rose.Solved)
                truthImage.style.opacity = rose.SolvedAt < 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - rose.SolvedAt) / 2.5f);
        }

        private void Rebuild()
        {
            shownVersion = MechanismPanels.Version;
            layer.Clear();
            wheelGlyphs.Clear(); paneQuads.Clear(); paneAngles.Clear();
            truthImage = null; rose = null;
            var p = MechanismPanels.Current;
            layer.style.display = p != null ? DisplayStyle.Flex : DisplayStyle.None;
            switch (p)
            {
                case NotePanel n: layer.Add(BuildNote(n)); break;
                case CipherPanel c: layer.Add(BuildCipher(c)); break;
                case RoseWindowPanel w: layer.Add(BuildRoseWindow(w)); break;
            }
        }

        // ------------------------------------------------------------------ note
        private VisualElement BuildNote(NotePanel n)
        {
            var p = RequiemMenus.Panel(n.Title, null, 1080);
            var body = RequiemUI.Text(n.Body, "sr-small", p);
            body.style.whiteSpace = WhiteSpace.Normal;
            body.style.unityTextAlign = TextAnchor.UpperLeft;
            body.style.alignSelf = Align.Stretch;
            if (n.Picture != null)
            {
                var pic = SpriteBox(n.Picture, 336, 336, p);
                pic.style.marginTop = 12;
            }
            if (n.SealSlot >= 0)
            {
                var row = Row(p);
                for (int i = 0; i < n.SealSlots; i++)
                {
                    var col = Column(row, 156);
                    RequiemUI.Text(Roman[Mathf.Min(i, Roman.Length - 1)], "sr-small sr-gold sr-center", col);
                    bool known = i == n.SealSlot;
                    var box = Box(col, 120, known ? new Color(0.30f, 0.26f, 0.16f) : new Color(0.14f, 0.15f, 0.18f));
                    if (known) Inset(SpriteBox(n.SealGlyph, 102, 102, box), 9);
                    else
                    {
                        var q = RequiemUI.Text("?", "sr-title sr-center", box);
                        q.style.flexGrow = 1;
                    }
                }
                RequiemUI.Text($"Records Vault lock - wheel {Roman[Mathf.Min(n.SealSlot, Roman.Length - 1)]}", "sr-small sr-center", p);
            }
            else if (n.Glyphs.Count > 0)
            {
                var row = Row(p);
                foreach (var (glyph, caption) in n.Glyphs)
                {
                    var col = Column(row, 225);
                    SpriteBox(glyph, 108, 108, col);
                    var cap = RequiemUI.Text(caption, "sr-tiny sr-center", col);
                    cap.style.whiteSpace = WhiteSpace.Normal;
                    cap.style.width = 220;
                }
            }
            if (!string.IsNullOrEmpty(n.Obtained))                                  // item just received — replaces the line at the bottom of the screen
            {
                RequiemUI.Deco("hint_line", "sr-rule", p);
                var got = RequiemUI.Text(n.Obtained, "sr-small sr-gold sr-center", p);
                got.style.whiteSpace = WhiteSpace.Normal;
            }
            RequiemUI.Text($"Press {GameInput.Label(GameAction.Interact)} or Esc to close.", "sr-tiny sr-gold sr-panel-foot", p);
            return p;
        }

        // ------------------------------------------------------------------ cipher lock
        private VisualElement BuildCipher(CipherPanel c)
        {
            int n = c.WheelCount;
            var p = RequiemMenus.Panel(c.Title, c.Hint, Mathf.Max(780, 225 * n + 120));
            if (upArrow == null) upArrow = Arrow(true);
            if (downArrow == null) downArrow = Arrow(false);
            var row = Row(p);
            for (int i = 0; i < n; i++)
            {
                int wheel = i;
                var col = Column(row, 225);
                RequiemUI.Text(Roman[Mathf.Min(i, Roman.Length - 1)], "sr-small sr-gold sr-center", col);
                col.Add(ArrowButton(upArrow, () => TurnWheel(c, wheel, +1)));
                var box = Box(col, 156, new Color(0.18f, 0.2f, 0.24f));
                var g = SpriteBox(c.WheelGlyph(i), 138, 138, box);
                Inset(g, 9);
                wheelGlyphs.Add(g);
                col.Add(ArrowButton(downArrow, () => TurnWheel(c, wheel, -1)));
            }
            RequiemUI.Text($"Click the arrows to turn each wheel.  {GameInput.Label(GameAction.Interact)} or Esc to leave.", "sr-tiny sr-gold sr-panel-foot", p);
            return p;
        }

        private void TurnWheel(CipherPanel c, int i, int delta)
        {
            c.Turn(i, delta);
            if (MechanismPanels.Current != c) return;           // just solved -> the panel has closed
            for (int k = 0; k < wheelGlyphs.Count; k++) SetSprite(wheelGlyphs[k], c.WheelGlyph(k));
        }

        private static Button ArrowButton(Texture2D tex, System.Action click)
        {
            var b = new Button(click) { text = "" };
            b.style.width = 90; b.style.height = 66;
            b.style.marginTop = 4; b.style.marginBottom = 4;
            b.style.paddingLeft = b.style.paddingRight = b.style.paddingTop = b.style.paddingBottom = 0;
            b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = b.style.borderBottomWidth = 0;
            b.style.backgroundColor = Color.clear;
            b.style.backgroundImage = new StyleBackground(tex);
            return b;
        }

        // ------------------------------------------------------------------ rose window
        private VisualElement BuildRoseWindow(RoseWindowPanel w)
        {
            rose = w;
            var p = RequiemMenus.Panel(w.Title, w.Subtitle, 840);
            const float img = 570f;
            var area = new VisualElement();
            area.style.width = img; area.style.height = img;
            area.style.marginTop = 6;
            p.Add(area);
            if (w.Picture == null)
            {
                RequiemUI.Text("(missing picture)", "sr-small sr-center", area);
            }
            else
            {
                int n = w.Grid;
                float cell = img / n;
                for (int i = 0; i < n * n; i++)
                {
                    int pane = i, cx = i % n, cy = i / n;                  // cy 0 = top row
                    var quad = new VisualElement();
                    RequiemUI.Abs(quad, cx * cell, cy * cell, cell, cell);
                    quad.style.overflow = Overflow.Hidden;
                    // a turn eases in over 0.14 s (UI Toolkit transition on real time - the panel pauses the game)
                    quad.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("rotate") };
                    quad.style.transitionDuration = new List<TimeValue> { new TimeValue(0.14f, TimeUnit.Second) };
                    quad.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut) };
                    var pic = SpriteBox(w.Picture, img, img, quad);
                    RequiemUI.Abs(pic, -cx * cell, -cy * cell, img, img);
                    pic.pickingMode = PickingMode.Ignore;
                    quad.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (rose == null || rose.Solved) return;
                        bool cw = e.button != 1;                        // right click rotates backwards
                        rose.Rotate(pane, cw);
                        if (pane < paneAngles.Count) paneAngles[pane] += cw ? 90f : -90f;
                        RefreshPanes();
                        e.StopPropagation();
                    });
                    area.Add(quad);
                    paneQuads.Add(quad);
                    paneAngles.Add(w.Rotation(i) * 90f);
                }
                // lead lines between the panes (the window's own leading) - gone once solved, so the truth picture reads clean
                if (!w.Solved)
                    for (int k = 1; k < n; k++)
                    {
                        var v = new VisualElement { pickingMode = PickingMode.Ignore };
                        RequiemUI.Abs(v, k * cell - 1f, 0, 2f, img);
                        v.style.backgroundColor = new Color(0.05f, 0.03f, 0.07f, 0.85f);
                        area.Add(v);
                        var h = new VisualElement { pickingMode = PickingMode.Ignore };
                        RequiemUI.Abs(h, 0, k * cell - 1f, img, 2f);
                        h.style.backgroundColor = new Color(0.05f, 0.03f, 0.07f, 0.85f);
                        area.Add(h);
                    }
                if (w.Truth != null && w.Solved)
                {
                    truthImage = SpriteBox(w.Truth, img, img, area);
                    RequiemUI.Abs(truthImage, 0, 0, img, img);
                    truthImage.pickingMode = PickingMode.Ignore;
                    truthImage.style.opacity = 0f;
                }
                RefreshPanes();
            }
            string key = GameInput.Label(GameAction.Interact);
            RequiemUI.Text(w.Solved ? $"{key} or Esc to close." : $"Click a pane to turn it (right click turns it back).  {key} or Esc to leave.",
                           "sr-tiny sr-gold sr-panel-foot", p);
            return p;
        }

        private void RefreshPanes()
        {
            if (rose == null) return;
            for (int i = 0; i < paneQuads.Count; i++)
            {
                var q = paneQuads[i];
                q.style.rotate = new Rotate(i < paneAngles.Count ? paneAngles[i] : rose.Rotation(i) * 90f);
                // pane already in place glows a soft gold - only once the assist has unlocked (RoseWindowMechanism `assist_after`)
                bool right = !rose.Solved && rose.Assist && rose.Rotation(i) == 0;
                float bw = right ? 3f : 0f;
                q.style.borderLeftWidth = q.style.borderRightWidth = q.style.borderTopWidth = q.style.borderBottomWidth = bw;
                q.style.borderLeftColor = q.style.borderRightColor = q.style.borderTopColor = q.style.borderBottomColor = Gold;
            }
        }

        // ------------------------------------------------------------------ build helpers
        private static VisualElement Row(VisualElement parent)
        {
            var r = new VisualElement { pickingMode = PickingMode.Ignore };
            r.style.flexDirection = FlexDirection.Row;
            r.style.justifyContent = Justify.Center;
            r.style.marginTop = 14;
            parent.Add(r);
            return r;
        }

        private static VisualElement Column(VisualElement parent, float width)
        {
            var c = new VisualElement { pickingMode = PickingMode.Ignore };
            c.style.width = width;
            c.style.alignItems = Align.Center;
            parent.Add(c);
            return c;
        }

        private static VisualElement Box(VisualElement parent, float size, Color bg)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore };
            b.style.width = size; b.style.height = size;
            b.style.backgroundColor = bg;
            b.style.marginTop = 4;
            b.style.justifyContent = Justify.Center;
            b.style.alignItems = Align.Center;
            parent.Add(b);
            return b;
        }

        private static VisualElement SpriteBox(Sprite sp, float w, float h, VisualElement parent)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.style.width = w; v.style.height = h;
            v.style.flexShrink = 0;
            SetSprite(v, sp);
            parent.Add(v);
            return v;
        }

        private static void SetSprite(VisualElement v, Sprite sp)
        {
            v.style.backgroundImage = sp != null ? new StyleBackground(sp) : new StyleBackground(StyleKeyword.None);
        }

        private static void Inset(VisualElement v, float px)
        {
            v.style.marginLeft = v.style.marginRight = v.style.marginTop = v.style.marginBottom = 0;
            v.style.width = new Length(100, LengthUnit.Percent);
            v.style.height = new Length(100, LengthUnit.Percent);
            v.style.flexShrink = 1;
            var parent = v.parent;
            if (parent != null) parent.style.paddingLeft = parent.style.paddingRight = parent.style.paddingTop = parent.style.paddingBottom = px;
        }

        /// <summary>Gold pixel arrow (wide base, sharp tip) — drawn in code.</summary>
        private static Texture2D Arrow(bool up)
        {
            const int N = 32;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int row = up ? y : N - 1 - y;
                    float halfW = (N - 1 - row) * 0.5f;
                    bool inside = row >= 4 && row <= N - 6 && Mathf.Abs(x - (N - 1) * 0.5f) <= halfW - 2f;
                    t.SetPixel(x, y, inside ? new Color(0.95f, 0.82f, 0.45f, 1f) : new Color(0, 0, 0, 0));
                }
            t.Apply();
            return t;
        }
    }
}
