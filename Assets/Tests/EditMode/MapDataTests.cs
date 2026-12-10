using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SoulRequiem.Gameplay;
using UnityEditor;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// Content validation of every Tiled map (read from the .tmx files, no scene loaded). Each check guards against a bug class the
    /// project actually hit: zone ids shared by a main map and its side map (Map 3 / 3b door), story scripts with a typo or a missing
    /// NPC, exits to a scene that is not built, hand-patched maps with duplicate object ids, blocking strips too thick to push back.
    /// Per-map checks run once per map file (shown as separate rows in the Test Runner).
    /// </summary>
    public class MapDataTests
    {
        private static IEnumerable<string> Maps() => ProjectData.MapNames();

        /// <summary>Commands StoryScenes.Play understands (keep in sync with its switch).</summary>
        private static readonly HashSet<string> StoryCommands = new HashSet<string>
        {
            "wait", "say", "narrate", "bubble", "hint", "sfx", "shake", "beat", "glow", "show", "hide", "set", "face",
            "walk", "ren", "warp", "look", "play", "fade", "slide", "exit", "cam", "camren",
        };

        private static readonly Regex TileCoord = new Regex(@"^-?\d+(\.\d+)?,-?\d+(\.\d+)?$");

        [Test]
        public void Project_has_the_ten_playable_maps()
        {
            Assert.GreaterOrEqual(ProjectData.MapPaths.Count, 10, "GamePackage/*/TiledMap Editor/Maps/map*.tmx");
        }

        [TestCaseSource(nameof(Maps))]
        public void Object_ids_are_unique_and_below_nextobjectid(string map)
        {
            var root = ProjectData.LoadMap(map);
            int next = int.Parse((string)root.Attribute("nextobjectid") ?? "0");
            var ids = ProjectData.Objects(root).Select(o => int.Parse((string)o.Attribute("id"))).ToList();
            var dup = ids.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.IsEmpty(dup, "duplicate object ids");
            Assert.IsTrue(ids.All(i => i < next), $"an object id is >= nextobjectid {next} - Tiled would reuse it");
        }

        [TestCaseSource(nameof(Maps))]
        public void Every_map_has_a_built_scene(string map)
        {
            string scene = ProjectData.SceneOf(map);
            Assert.IsTrue(BuiltScenes().Contains(scene), $"{map} -> scene {scene} is not enabled in Build Settings");
        }

        [Test]
        public void Zone_ids_are_unique_within_each_flag_group()
        {
            var seen = new Dictionary<string, List<string>>();
            foreach (var map in Maps())
            {
                string group = ProjectData.GroupOf(map);
                foreach (var o in ProjectData.Objects(ProjectData.LoadMap(map)).Where(o => ProjectData.Type(o) == "zone"))
                {
                    string key = group + " / " + ProjectData.Prop(o, "zone_id");
                    if (!seen.TryGetValue(key, out var l)) seen[key] = l = new List<string>();
                    l.Add(map + "#" + (string)o.Attribute("id"));
                }
            }
            var dups = seen.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key + ": " + string.Join(", ", kv.Value)).ToList();
            Assert.IsEmpty(dups, "maps of one flag_group share their flags, so a zone id used twice opens / closes both zones");
        }

        /// <summary>Object types MapLayout only reads from the "triggers" layer - anywhere else they are dead objects.</summary>
        private static readonly HashSet<string> TriggerTypes = new HashSet<string>
        {
            "pickup", "sign", "checkpoint", "exit", "portal", "turn_back", "story", "player_start", "boss",
        };

        [TestCaseSource(nameof(Maps))]
        public void Trigger_objects_sit_in_the_triggers_layer(string map)
        {
            // map2b's Rampart Forms book lay in the "mechanics" layer: never registered as a pickup, so it could not be taken
            var bad = ProjectData.LoadMap(map).Descendants("objectgroup")
                .Where(g => (string)g.Attribute("name") != "triggers")
                .SelectMany(g => g.Elements("object").Where(o => TriggerTypes.Contains(ProjectData.Type(o)))
                    .Select(o => $"{ProjectData.Name(o)} ({ProjectData.Type(o)}) in layer '{(string)g.Attribute("name")}'"))
                .ToList();
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Maps))]
        public void Map_has_a_quest_file_and_minimap_unless_marked_off(string map)
        {
            string scene = ProjectData.SceneOf(map);
            var mp = ProjectData.MapProps(ProjectData.LoadMap(map));
            string dir = System.IO.Path.Combine(ProjectData.AssetsDir, "Resources");
            if (!(mp.TryGetValue("no_quest", out var nq) && nq == "true"))
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(dir, "Quests", scene + ".json")), $"no Quests/{scene}.json (or set map property no_quest)");
            if (!(mp.TryGetValue("no_minimap", out var nm) && nm == "true"))
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(dir, "Minimap", scene + ".png")), $"no Minimap/{scene}.png (or set map property no_minimap)");
        }

        [TestCaseSource(nameof(Maps))]
        public void Every_zone_has_a_zone_id(string map)
        {
            var bad = ProjectData.Objects(ProjectData.LoadMap(map))
                .Where(o => ProjectData.Type(o) == "zone" && string.IsNullOrEmpty(ProjectData.Prop(o, "zone_id")))
                .Select(ProjectData.Name).ToList();
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Maps))]
        public void Story_scripts_use_known_commands_and_existing_NPCs(string map)
        {
            var root = ProjectData.LoadMap(map);
            var npcs = new HashSet<string>(ProjectData.Objects(root).Where(o => ProjectData.Type(o) == "villager").Select(ProjectData.Name));
            var problems = new List<string>();
            foreach (var o in ProjectData.Objects(root).Where(o => ProjectData.Type(o) == "story"))
            {
                string script = ProjectData.Prop(o, "script").Replace("\\n", "\n");
                foreach (var raw in script.Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int sp = line.IndexOf(' ');
                    string cmd = (sp < 0 ? line : line.Substring(0, sp)).ToLowerInvariant();
                    string arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
                    string where = ProjectData.Name(o) + ": '" + line + "'";
                    if (!StoryCommands.Contains(cmd)) { problems.Add("unknown command - " + where); continue; }
                    if ((cmd == "walk" || cmd == "look" || cmd == "play" || cmd == "warp") && arg.Length > 0)
                    {
                        string who = arg.Split(' ')[0];
                        if (!npcs.Contains(who)) problems.Add("no villager '" + who + "' - " + where);
                    }
                    if (cmd == "bubble" && arg.Contains(":"))
                    {
                        string who = arg.Substring(0, arg.IndexOf(':')).Trim();
                        if (who.ToLowerInvariant() != "ren" && !TileCoord.IsMatch(who) && !npcs.Contains(who)) problems.Add("no speaker '" + who + "' - " + where);
                    }
                }
            }
            Assert.IsEmpty(problems);
        }

        /// <remarks>An exit to content that does not exist yet (Map 4 `to_map5`) is marked `planned = true` in Tiled and skipped here -
        /// it stays locked in game (its `requires` flag is never set) until that map is built.</remarks>
        [TestCaseSource(nameof(Maps))]
        public void Exits_lead_to_built_scenes(string map)
        {
            var built = BuiltScenes();
            var bad = ProjectData.Objects(ProjectData.LoadMap(map))
                .Where(o => ProjectData.Type(o) == "exit" && ProjectData.Prop(o, "planned") != "true")
                .Select(o => new { name = ProjectData.Name(o), target = ProjectData.Prop(o, "target") })
                .Where(e => string.IsNullOrEmpty(e.target) || !built.Contains(SceneTransition.SceneName(e.target)))
                .Select(e => e.name + " -> " + e.target).ToList();
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Maps))]
        public void Skill_ids_on_the_map_exist_in_the_library(string map)
        {
            var bad = new List<string>();
            foreach (var o in ProjectData.Objects(ProjectData.LoadMap(map)))
                foreach (var key in new[] { "skill_id", "gift_skill", "relic_skill" })
                {
                    string id = ProjectData.Prop(o, key);
                    if (id.Length > 0 && PlayerLoadout.Find(id) == null) bad.Add(ProjectData.Name(o) + "." + key + " = " + id);
                }
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Maps))]
        public void Blocking_strips_are_thin_enough_to_push_back(string map)
        {
            // MapTriggerHandler.OnTurnBack ignores strips thicker than 0.7 world units - such a strip silently blocks nothing
            var bad = new List<string>();
            foreach (var o in ProjectData.Objects(ProjectData.LoadMap(map)).Where(o => ProjectData.Type(o) == "turn_back"))
            {
                float thin = System.Math.Min(ProjectData.Num(o, "width"), ProjectData.Num(o, "height")) * ProjectData.UnitsPerPixel;
                if (thin > 0.7f) bad.Add($"{ProjectData.Name(o)} is {thin:0.##} u thick");
                string from = ProjectData.Prop(o, "only_from");
                if (from.Length > 0 && from != "east" && from != "west" && from != "north" && from != "south") bad.Add($"{ProjectData.Name(o)}: only_from '{from}'");
            }
            Assert.IsEmpty(bad);
        }

        [TestCaseSource(nameof(Maps))]
        public void Rose_windows_are_scrambled_and_fully_described(string map)
        {
            foreach (var o in ProjectData.Objects(ProjectData.LoadMap(map)).Where(o => ProjectData.Type(o) == "rosewindow"))
            {
                int grid = int.Parse(ProjectData.Prop(o, "grid", "2"));
                var start = ProjectData.Prop(o, "start", "1,2,3,1").Split(',').Select(s => int.Parse(s.Trim()) % 4).ToArray();
                Assert.AreEqual(grid * grid, start.Length, ProjectData.Name(o) + ": one start angle per pane");
                Assert.IsTrue(start.Any(a => a != 0), ProjectData.Name(o) + ": the window must not start solved");
            }
        }

        private static HashSet<string> BuiltScenes() => new HashSet<string>(
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)));
    }
}
