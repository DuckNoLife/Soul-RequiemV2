using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// File helpers shared by the data-validation tests. They read the project's own data straight from disk - the Tiled maps (.tmx /
    /// .tsx), the quest JSON (Resources/Quests) and the C# sources - so no scene and no Play mode are needed.
    /// Used by MapDataTests, QuestDataTests and AssetImportTests.
    /// </summary>
    internal static class ProjectData
    {
        /// <summary>World units per pixel (sprites and maps are imported at 100 pixels per unit).</summary>
        public const float UnitsPerPixel = 0.01f;

        public static string AssetsDir => Application.dataPath;
        public static string ProjectDir => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        /// <summary>Full path -> "Assets/..." path (what AssetDatabase / AssetImporter expect).</summary>
        public static string ToAssetPath(string fullPath)
        {
            string p = Path.GetFullPath(fullPath).Replace('\\', '/');
            string root = ProjectDir.Replace('\\', '/').TrimEnd('/') + "/";
            return p.StartsWith(root) ? p.Substring(root.Length) : p;
        }

        // ------------------------------------------------------------------ maps
        private static List<string> mapPaths;

        /// <summary>Every playable Tiled map: GamePackage/*/TiledMap Editor/Maps/map*.tmx.</summary>
        public static IReadOnlyList<string> MapPaths
        {
            get
            {
                if (mapPaths != null) return mapPaths;
                mapPaths = Directory.GetFiles(Path.Combine(AssetsDir, "GamePackage"), "map*.tmx", SearchOption.AllDirectories)
                    .Where(p => p.Replace('\\', '/').Contains("/TiledMap Editor/Maps/"))
                    .OrderBy(p => Path.GetFileName(p))
                    .ToList();
                return mapPaths;
            }
        }

        /// <summary>Map file names - the argument of the per-map test cases (shown in the Test Runner).</summary>
        public static IEnumerable<string> MapNames() => MapPaths.Select(Path.GetFileName);

        public static string MapPath(string fileName) => MapPaths.First(p => Path.GetFileName(p) == fileName);

        private static readonly Dictionary<string, XElement> mapCache = new Dictionary<string, XElement>();

        public static XElement LoadMap(string fileName)
        {
            if (!mapCache.TryGetValue(fileName, out var root)) mapCache[fileName] = root = XDocument.Load(MapPath(fileName)).Root;
            return root;
        }

        /// <summary>Every &lt;object&gt; of the map, whatever layer or group it sits in.</summary>
        public static IEnumerable<XElement> Objects(XElement map) => map.Descendants("object");

        public static string Type(XElement obj) => (string)obj.Attribute("type") ?? "";
        public static string Name(XElement obj) => (string)obj.Attribute("name") ?? "";
        public static float Num(XElement obj, string attr) => float.Parse((string)obj.Attribute(attr) ?? "0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Custom properties of a Tiled object (value attribute, or the element text for multi-line values).</summary>
        public static Dictionary<string, string> Props(XElement obj)
        {
            var d = new Dictionary<string, string>();
            var ps = obj.Element("properties");
            if (ps == null) return d;
            foreach (var p in ps.Elements("property"))
                d[(string)p.Attribute("name") ?? ""] = (string)p.Attribute("value") ?? p.Value ?? "";
            return d;
        }

        public static string Prop(XElement obj, string name, string fallback = "") => Props(obj).TryGetValue(name, out var v) ? v : fallback;

        /// <summary>The map's own properties (flag_group, disarm_until...).</summary>
        public static Dictionary<string, string> MapProps(XElement map) => Props(map);

        /// <summary>Scene of a map file, by the project's naming rule: map3b_kings_barrow -> Map3b_KingsBarrow.</summary>
        public static string SceneOf(string mapFileName)
        {
            var parts = Path.GetFileNameWithoutExtension(mapFileName).Split('_');
            var sb = new StringBuilder();
            sb.Append(char.ToUpperInvariant(parts[0][0])).Append(parts[0].Substring(1)).Append('_');
            for (int i = 1; i < parts.Length; i++)
                if (parts[i].Length > 0) sb.Append(char.ToUpperInvariant(parts[i][0])).Append(parts[i].Substring(1));
            return sb.ToString();
        }

        /// <summary>Flag group of a map: map property `flag_group`, otherwise its scene name (MapEncounterDirector uses the same rule).</summary>
        public static string GroupOf(string mapFileName)
        {
            var mp = MapProps(LoadMap(mapFileName));
            return mp.TryGetValue("flag_group", out var g) && !string.IsNullOrEmpty(g) ? g : SceneOf(mapFileName);
        }

        // ------------------------------------------------------------------ code
        private static string allCode;

        /// <summary>Every C# source of the game (Assets/Scripts), concatenated - for "is this name used / produced in code" checks.</summary>
        public static string AllCode
        {
            get
            {
                if (allCode != null) return allCode;
                var sb = new StringBuilder();
                foreach (var f in Directory.GetFiles(Path.Combine(AssetsDir, "Scripts"), "*.cs", SearchOption.AllDirectories))
                    sb.Append(File.ReadAllText(f)).Append('\n');
                return allCode = sb.ToString();
            }
        }

        public static IEnumerable<string> CodeFiles() => Directory.GetFiles(Path.Combine(AssetsDir, "Scripts"), "*.cs", SearchOption.AllDirectories);

        // ------------------------------------------------------------------ images
        /// <summary>Width / height from a PNG header (no texture import needed). Null for anything that is not a PNG.</summary>
        public static Vector2Int? PngSize(string fullPath)
        {
            var b = new byte[24];
            using (var f = File.OpenRead(fullPath)) { if (f.Read(b, 0, 24) < 24) return null; }
            if (b[0] != 0x89 || b[1] != 0x50 || b[2] != 0x4E || b[3] != 0x47) return null;
            int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            int h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
            return new Vector2Int(w, h);
        }
    }
}
