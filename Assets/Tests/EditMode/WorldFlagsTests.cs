using System.Collections.Generic;
using NUnit.Framework;
using SoulRequiem.Gameplay;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// WorldFlags is the backbone of every map: zones, gates, quests, puzzles and the save all talk through flags.
    /// These tests pin the query language used in Tiled properties: "a,b" = all of them, "a|b" = any of them, empty = always true.
    /// </summary>
    public class WorldFlagsTests
    {
        [Test]
        public void Set_flag_is_reported_by_Has_and_All()
        {
            var f = new WorldFlags();
            f.Set("z1_cleared");
            Assert.IsTrue(f.Has("z1_cleared"));
            Assert.IsFalse(f.Has("z2_cleared"));
            CollectionAssert.Contains(f.All, "z1_cleared");
        }

        [Test]
        public void Names_are_trimmed_on_set_and_query()
        {
            var f = new WorldFlags();
            f.Set("  pell_free ");
            Assert.IsTrue(f.Has("pell_free"));
            Assert.IsTrue(f.Has(" pell_free"));
        }

        [Test]
        public void Empty_or_null_flag_is_never_set()
        {
            var f = new WorldFlags();
            f.Set("");
            f.Set(null);
            Assert.AreEqual(0, f.All.Count);
            Assert.IsFalse(f.Has(""));
        }

        [Test]
        public void Changed_fires_once_per_new_flag()
        {
            var f = new WorldFlags();
            var heard = new List<string>();
            f.Changed += heard.Add;
            f.Set("a");
            f.Set("a");
            f.Set("b");
            CollectionAssert.AreEqual(new[] { "a", "b" }, heard);
        }

        [Test]
        public void Unset_removes_the_flag_and_fires_Removed()
        {
            var f = new WorldFlags();
            string removed = null;
            f.Removed += x => removed = x;
            f.Set("zone_started");
            f.Unset("zone_started");
            Assert.IsFalse(f.Has("zone_started"));
            Assert.AreEqual("zone_started", removed);
        }

        [TestCase("", ExpectedResult = true)]
        [TestCase(null, ExpectedResult = true)]
        [TestCase("a", ExpectedResult = true)]
        [TestCase("a,b", ExpectedResult = true)]
        [TestCase("a,c", ExpectedResult = false)]
        [TestCase("c|a", ExpectedResult = true)]
        [TestCase("c|d", ExpectedResult = false)]
        [TestCase("a,c|b", ExpectedResult = true)]
        [TestCase("a, c | b ", ExpectedResult = true)]
        [TestCase("c|d,a", ExpectedResult = false)]
        public bool HasAll_supports_AND_with_comma_and_OR_with_pipe(string query)
        {
            var f = new WorldFlags();
            f.Set("a");
            f.Set("b");
            return f.HasAll(query);
        }

        [Test]
        public void AfterSet_callback_runs_for_new_flags_only()
        {
            int calls = 0;
            var f = new WorldFlags(_ => calls++);
            f.Set("x");
            f.Set("x");
            Assert.AreEqual(1, calls);
        }
    }
}
