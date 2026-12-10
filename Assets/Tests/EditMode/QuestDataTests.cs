using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SoulRequiem.Gameplay;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// Quest files (Resources/Quests/&lt;scene&gt;.json, read by QuestTracker). Checks they parse, every step is complete, every waypoint
    /// lies inside its map, and every flag a quest waits for is produced somewhere - by the map data (zone / pickup / rest point /
    /// story / key names, `sets`, script `set` lines...) or by the code. A typo in a flag name would otherwise leave a quest stuck forever.
    /// </summary>
    public class QuestDataTests
    {
        private static IEnumerable<string> Quests() =>
            Directory.GetFiles(Path.Combine(ProjectData.AssetsDir, "Resources", "Quests"), "*.json").Select(Path.GetFileName).OrderBy(n => n);

        private static QuestTracker.Data Load(string file) =>
            JsonUtility.FromJson<QuestTracker.Data>(File.ReadAllText(Path.Combine(ProjectData.AssetsDir, "Resources", "Quests", file)));

        private static string MapOfQuest(string file)
        {
            string scene = Path.GetFileNameWithoutExtension(file);
            return ProjectData.MapNames().FirstOrDefault(m => ProjectData.SceneOf(m) == scene);
        }

        [TestCaseSource(nameof(Quests))]
        public void Quest_parses_and_every_step_is_complete(string file)
        {
            var d = Load(file);
            Assert.IsNotNull(d);
            Assert.IsNotEmpty(d.steps, "no steps");
            foreach (var s in d.steps)
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.title), "step without title");
                Assert.IsFalse(string.IsNullOrEmpty(s.done), $"'{s.title}' has no done flag");
                Assert.IsNotEmpty(s.targets, $"'{s.title}' has no target for the arrow");
            }
            foreach (var dt in d.detours) Assert.IsFalse(string.IsNullOrEmpty(dt.label) || string.IsNullOrEmpty(dt.done), "detour needs label + done");
        }

        [TestCaseSource(nameof(Quests))]
        public void Quest_has_a_map(string file)
        {
            Assert.IsNotNull(MapOfQuest(file), $"no map file for scene {Path.GetFileNameWithoutExtension(file)}");
        }

        [TestCaseSource(nameof(Quests))]
        public void Waypoints_are_inside_the_map(string file)
        {
            string map = MapOfQuest(file);
            Assume.That(map, Is.Not.Null);
            var root = ProjectData.LoadMap(map);
            int w = int.Parse((string)root.Attribute("width")), h = int.Parse((string)root.Attribute("height"));
            var bad = new List<string>();
            void Check(string label, float x, float y) { if (x < 0 || y < 0 || x > w || y > h) bad.Add($"{label} ({x}, {y}) outside {w}x{h}"); }
            var d = Load(file);
            foreach (var s in d.steps)
                foreach (var t in s.targets)
                {
                    Check(t.label, t.x, t.y);
                    if (!string.IsNullOrEmpty(t.pre)) Check("pre of " + t.label, t.preX, t.preY);
                }
            foreach (var dt in d.detours) Check(dt.label, dt.x, dt.y);
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Quests))]
        public void Every_flag_the_quest_waits_for_is_produced_somewhere(string file)
        {
            var known = KnownFlags();
            var d = Load(file);
            var queries = new List<string>();
            foreach (var s in d.steps)
            {
                queries.Add(s.done);
                foreach (var t in s.targets) { queries.Add(t.done); queries.Add(t.pre); }
            }
            foreach (var dt in d.detours) { queries.Add(dt.when); queries.Add(dt.done); }
            var unknown = queries.Where(q => !string.IsNullOrEmpty(q))
                .SelectMany(q => q.Split(',', '|')).Select(f => f.Trim()).Where(f => f.Length > 0)
                .Where(f => !Produced(f, known)).Distinct().ToList();
            Assert.IsEmpty(unknown, "flags no map object and no code ever sets (typo?)");
        }

        // ------------------------------------------------------------------ flag producers
        private class Known
        {
            public readonly HashSet<string> exact = new HashSet<string>();
            public readonly List<string> prefixes = new List<string>(), suffixes = new List<string>();
        }

        private static Known known;
        private static readonly Regex Word = new Regex(@"[A-Za-z0-9_]+");

        private static bool Produced(string flag, Known k) =>
            k.exact.Contains(flag) || k.prefixes.Any(p => flag.StartsWith(p)) || k.suffixes.Any(x => flag.EndsWith(x));

        /// <summary>Every flag name the project can produce: words in map properties, names generated from map objects, code literals,
        /// and the prefixes / suffixes the code builds flags with ("picked_" + name, id + "_cleared"...).</summary>
        private static Known KnownFlags()
        {
            if (known != null) return known;
            var k = new Known();
            foreach (var map in ProjectData.MapNames())
                foreach (var o in ProjectData.Objects(ProjectData.LoadMap(map)))
                {
                    var p = ProjectData.Props(o);
                    foreach (var v in p.Values) foreach (Match m in Word.Matches(v.Replace("\\n", " "))) k.exact.Add(m.Value);
                    string name = ProjectData.Name(o), type = ProjectData.Type(o);
                    if (type == "zone" && p.TryGetValue("zone_id", out var z)) { k.exact.Add(z + "_started"); k.exact.Add(z + "_cleared"); k.exact.Add(MapFog.SeenPrefix + z); }
                    if (type == "pickup") k.exact.Add("picked_" + name);
                    if (type == "checkpoint") k.exact.Add("lit_" + name);
                    if (type == "story") k.exact.Add("scene_" + name);
                    if (p.TryGetValue("key_id", out var key)) k.exact.Add("key_" + key);
                    if (p.TryGetValue("stage", out var st)) foreach (var s in st.Split(',')) k.exact.Add("stage_" + s.Trim() + "_done");
                }
            string code = ProjectData.AllCode;
            foreach (Match m in Regex.Matches(code, "\"([A-Za-z0-9_]+)\"")) k.exact.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(code, "\"([A-Za-z0-9_]+_)\"\\s*\\+")) k.prefixes.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(code, "\\+\\s*\"(_[A-Za-z0-9_]+)\"")) k.suffixes.Add(m.Groups[1].Value);
            return known = k;
        }
    }
}
