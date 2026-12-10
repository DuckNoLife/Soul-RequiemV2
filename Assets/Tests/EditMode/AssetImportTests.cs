using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// Asset checks. (1) Every VFX name written in code exists in Resources/VFX - a typo only shows up as a missing effect in game.
    /// (2) Pixel-art import rules for every VFX sheet and every tileset image the maps use: Point filter, no compression, Max Size at
    /// least the image size. Breaking them gave the grid seams on Map 1 grass and the blurry Minotaur / Grok (Unity downscales
    /// oversized textures and blurs / compresses them).
    /// </summary>
    public class AssetImportTests
    {
        private static string VfxDir => Path.Combine(ProjectData.AssetsDir, "Resources", "VFX");

        /// <summary>Literal names passed to SpriteVfx.Spawn / SpawnAttached / Load, Fx(...) helpers and `popFx = "..."`.
        /// Names built by concatenation ("slash_" + n) and the "none" sentinel are skipped.</summary>
        private static readonly Regex VfxRef = new Regex("(?:SpriteVfx\\.(?:Spawn|SpawnAttached|Load)\\(|\\bFx\\(|popFx\\s*=\\s*)\\s*\"([A-Za-z0-9_/]+)\"(\\s*\\+)?");

        [Test]
        public void Every_VFX_named_in_code_exists()
        {
            var missing = new List<string>();
            int checkedRefs = 0;
            foreach (var file in ProjectData.CodeFiles())
                foreach (Match m in VfxRef.Matches(File.ReadAllText(file)))
                {
                    string name = m.Groups[1].Value;
                    if (m.Groups[2].Success || name == "none") continue;
                    checkedRefs++;
                    if (!File.Exists(Path.Combine(VfxDir, name + ".png"))) missing.Add(Path.GetFileName(file) + ": " + name);
                }
            Assert.Greater(checkedRefs, 50, "the reference scan found almost nothing - the regex no longer matches the code style");
            Assert.IsEmpty(missing.Distinct().ToList());
        }

        [Test]
        public void VFX_sheets_use_pixel_art_import_settings()
        {
            var files = Directory.GetFiles(VfxDir, "*.png", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files);
            Assert.IsEmpty(ImportProblems(files));
        }

        [Test]
        public void Tileset_images_used_by_the_maps_use_pixel_art_import_settings()
        {
            var images = new HashSet<string>();
            foreach (var mapPath in ProjectData.MapPaths)
            {
                var root = ProjectData.LoadMap(Path.GetFileName(mapPath));
                string mapDir = Path.GetDirectoryName(mapPath);
                foreach (var ts in root.Elements("tileset"))
                {
                    string src = (string)ts.Attribute("source");
                    XElement tsx = ts;
                    string baseDir = mapDir;
                    if (!string.IsNullOrEmpty(src))
                    {
                        string tsxPath = Path.GetFullPath(Path.Combine(mapDir, src));
                        if (!File.Exists(tsxPath)) { images.Add("MISSING TSX " + tsxPath); continue; }
                        tsx = XDocument.Load(tsxPath).Root;
                        baseDir = Path.GetDirectoryName(tsxPath);
                    }
                    foreach (var img in tsx.Descendants("image"))
                    {
                        string s = (string)img.Attribute("source");
                        if (!string.IsNullOrEmpty(s)) images.Add(Path.GetFullPath(Path.Combine(baseDir, s)));
                    }
                }
            }
            var missing = images.Where(p => p.StartsWith("MISSING") || !File.Exists(p)).ToList();
            Assert.IsEmpty(missing, "tilesets / images referenced by the maps but missing on disk");
            Assert.IsEmpty(ImportProblems(images.Where(p => p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))));
        }

        private static List<string> ImportProblems(IEnumerable<string> fullPaths)
        {
            var bad = new List<string>();
            foreach (var full in fullPaths)
            {
                string asset = ProjectData.ToAssetPath(full);
                var imp = AssetImporter.GetAtPath(asset) as TextureImporter;
                if (imp == null) { bad.Add(asset + ": not imported as a texture"); continue; }
                var size = ProjectData.PngSize(full);
                int longEdge = size.HasValue ? Mathf.Max(size.Value.x, size.Value.y) : 0;
                if (imp.filterMode != FilterMode.Point) bad.Add(asset + ": filter " + imp.filterMode + " (Point)");
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) bad.Add(asset + ": compression " + imp.textureCompression + " (None)");
                if (imp.maxTextureSize < longEdge) bad.Add(asset + $": Max Size {imp.maxTextureSize} < {longEdge} px (Unity downscales it)");
                var pc = imp.GetPlatformTextureSettings("Standalone");
                if (pc != null && pc.overridden && pc.maxTextureSize < longEdge) bad.Add(asset + $": Standalone override Max Size {pc.maxTextureSize} < {longEdge} px");
            }
            return bad;
        }
    }
}
