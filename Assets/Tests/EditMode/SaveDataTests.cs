using System.Linq;
using NUnit.Framework;
using SoulRequiem.Gameplay;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// The save file is SaveGame.Data serialised with JsonUtility. These tests check the JSON round trip and the chapter logic used by
    /// Continue and the Chapters screen - all in memory, the real save file on disk is never touched.
    /// </summary>
    public class SaveDataTests
    {
        private static SaveGame.Data Sample() => new SaveGame.Data
        {
            scene = "Map2_UndercityOfVael",
            flags = new[] { "r1_cleared", "lit_rest_cistern" },
            rx = 3.5f, ry = -21.25f,
            potions = 2, maxPotions = 4,
            owned = new[] { "ground_slam", "ichor_flask" },
            equipped = new[] { "ground_slam", "", "" },
            healPercent = 0.5f,
            weapon = "katana",
            savedAt = "2026-12-06 13:48",
            groups = new[]
            {
                new SaveGame.Group { id = "Map1_GreystonePlains", chapter = 1, scene = "Map1_GreystonePlains", hasPoint = true, rx = 34f, ry = -6f, flags = new[] { "grok_tusk" } },
            },
            chapters = new[] { 1, 2 },
            noPoint = true,
            note = "runtime only",
        };

        [Test]
        public void Json_round_trip_keeps_every_saved_field()
        {
            var a = Sample();
            var b = JsonUtility.FromJson<SaveGame.Data>(JsonUtility.ToJson(a));
            Assert.AreEqual(a.version, b.version);
            Assert.AreEqual(a.scene, b.scene);
            CollectionAssert.AreEqual(a.flags, b.flags);
            Assert.AreEqual(a.rx, b.rx, 1e-4f);
            Assert.AreEqual(a.ry, b.ry, 1e-4f);
            Assert.AreEqual(a.potions, b.potions);
            Assert.AreEqual(a.maxPotions, b.maxPotions);
            CollectionAssert.AreEqual(a.owned, b.owned);
            CollectionAssert.AreEqual(a.equipped, b.equipped);
            Assert.AreEqual(a.weapon, b.weapon);
            CollectionAssert.AreEqual(a.chapters, b.chapters);
            Assert.AreEqual(1, b.groups.Length);
            Assert.AreEqual("Map1_GreystonePlains", b.groups[0].id);
            CollectionAssert.AreEqual(new[] { "grok_tusk" }, b.groups[0].flags);
        }

        [Test]
        public void Runtime_only_fields_are_not_written_to_the_file()
        {
            string json = JsonUtility.ToJson(Sample());
            StringAssert.DoesNotContain("noPoint", json);
            StringAssert.DoesNotContain("runtime only", json);
        }

        [Test]
        public void New_save_defaults_to_the_current_version()
        {
            Assert.AreEqual(SaveGame.Version, new SaveGame.Data().version);
        }

        [Test]
        public void Reached_chapters_merge_list_groups_and_current_scene()
        {
            var d = Sample();
            d.chapters = new[] { 1 };
            d.groups = new[] { new SaveGame.Group { id = "g3", chapter = 3, scene = "Map3_ValeOfGraves" } };
            var set = SaveGame.ReachedChapters(d);
            CollectionAssert.IsSupersetOf(set, new[] { 1, 2, 3 });       // 1 listed, 3 from a group, 2 = the saved scene's chapter
        }

        [Test]
        public void Old_v1_save_counts_every_chapter_up_to_the_saved_one()
        {
            var d = new SaveGame.Data { version = 1, scene = "Map3_ValeOfGraves" };
            int cur = ChapterBook.Of(d.scene);
            Assume.That(cur, Is.GreaterThan(1));
            var set = SaveGame.ReachedChapters(d);
            for (int c = 1; c <= cur; c++) Assert.IsTrue(set.Contains(c), "chapter " + c);
        }

        [Test]
        public void All_flags_unions_current_and_every_group()
        {
            var all = SaveGame.AllFlags(Sample());
            CollectionAssert.IsSupersetOf(all, new[] { "r1_cleared", "lit_rest_cistern", "grok_tusk" });
        }

        [Test]
        public void Chapter_group_prefers_the_one_with_a_campfire()
        {
            var d = Sample();
            d.groups = new[]
            {
                new SaveGame.Group { id = "side", chapter = 1, scene = "Map1b_HermitsHollow", hasPoint = false },
                new SaveGame.Group { id = "main", chapter = 1, scene = "Map1_GreystonePlains", hasPoint = true },
            };
            Assert.AreEqual("main", SaveGame.GroupFor(d, 1).id);
        }

        [TestCase("Map1_GreystonePlains", ExpectedResult = 1)]
        [TestCase("Map3b_KingsBarrow", ExpectedResult = 3)]
        [TestCase("Map4d_DrillYard", ExpectedResult = 4)]
        [TestCase("Title", ExpectedResult = 0)]
        [TestCase("", ExpectedResult = 0)]
        public int Chapter_of_scene_follows_the_map_number(string scene) => ChapterBook.Of(scene);

        [Test]
        public void Every_playable_chapter_entry_is_a_map_of_that_chapter()
        {
            foreach (var ch in ChapterBook.All.Where(c => c.Playable))
                Assert.AreEqual(ch.n, ChapterBook.Of(ch.entry), ch.entry);
        }
    }
}
