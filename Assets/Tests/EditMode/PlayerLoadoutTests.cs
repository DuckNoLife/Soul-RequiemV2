using System.Linq;
using NUnit.Framework;
using SoulRequiem.Gameplay;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// PlayerLoadout = owned mantras + the 3 sockets. Covers learning (with / without auto-attune), attuning, swapping, clearing,
    /// and mantra sets (a set fills every socket; attuning a single mantra breaks it). Uses the real skill library (Resources/Skills).
    /// </summary>
    public class PlayerLoadoutTests
    {
        private GameObject go;
        private PlayerLoadout lo;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Loadout Test");
            lo = go.AddComponent<PlayerLoadout>();
            lo.owned.Clear();
            for (int i = 0; i < PlayerLoadout.SlotCount; i++) lo.slots[i] = null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        private static SkillDefinition[] Singles(int n)
        {
            var s = PlayerLoadout.Library.Where(x => x != null && !PlayerLoadout.InSet(x)).Take(n).ToArray();
            if (s.Length < n) Assert.Ignore($"needs {n} single mantras in Resources/Skills");
            return s;
        }

        [Test]
        public void Library_ids_are_unique_and_findable()
        {
            var ids = PlayerLoadout.Library.Where(x => x != null).Select(x => x.id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            foreach (var id in ids) Assert.IsNotNull(PlayerLoadout.Find(id), id);
            Assert.IsNotNull(PlayerLoadout.Find("ground_slam"), "Earthshatter (rest gift on Map 1) must exist");
        }

        [Test]
        public void Unlock_with_auto_attune_fills_the_first_free_socket()
        {
            var s = Singles(1)[0];
            lo.Unlock(s);
            Assert.IsTrue(lo.Owns(s));
            Assert.AreSame(s, lo.SkillAt(0));
        }

        [Test]
        public void Unlock_without_auto_attune_leaves_it_loose()
        {
            var s = Singles(1)[0];
            lo.Unlock(s, false);
            Assert.IsTrue(lo.Owns(s));
            Assert.IsNull(lo.SkillAt(0));
        }

        [Test]
        public void Learning_twice_does_not_duplicate()
        {
            var s = Singles(1)[0];
            lo.Unlock(s);
            lo.Unlock(s);
            Assert.AreEqual(1, lo.owned.Count(x => x == s));
        }

        [Test]
        public void Cannot_attune_a_mantra_that_is_not_owned()
        {
            var s = Singles(1)[0];
            lo.Equip(0, s);
            Assert.IsNull(lo.SkillAt(0));
        }

        [Test]
        public void Attuning_to_an_occupied_socket_swaps_the_two()
        {
            var s = Singles(2);
            lo.Unlock(s[0]);                 // socket 0
            lo.Unlock(s[1]);                 // socket 1
            lo.Equip(0, s[1]);
            Assert.AreSame(s[1], lo.SkillAt(0));
            Assert.AreSame(s[0], lo.SkillAt(1));
        }

        [Test]
        public void Equip_null_clears_the_socket()
        {
            var s = Singles(1)[0];
            lo.Unlock(s);
            lo.Equip(0, null);
            Assert.IsNull(lo.SkillAt(0));
            Assert.IsTrue(lo.Owns(s), "clearing a socket never forgets the mantra");
        }

        [Test]
        public void Changed_event_fires_on_attune()
        {
            var s = Singles(1)[0];
            lo.Unlock(s, false);
            int n = 0;
            lo.Changed += () => n++;
            lo.Equip(1, s);
            Assert.Greater(n, 0);
        }

        [Test]
        public void A_set_fills_its_sockets_and_a_single_mantra_breaks_it()
        {
            var member = PlayerLoadout.Library.FirstOrDefault(PlayerLoadout.InSet);
            if (member == null) Assert.Ignore("no mantra set in Resources/Skills");
            var set = PlayerLoadout.SetOf(member);
            lo.Unlock(member, false);                                    // learning one member learns the whole set
            foreach (var m in set) Assert.IsTrue(lo.Owns(m), m.id);
            lo.Equip(0, member);
            foreach (var m in set)
                if (m.setSlot >= 0 && m.setSlot < PlayerLoadout.SlotCount) Assert.AreSame(m, lo.SkillAt(m.setSlot), m.id);

            var single = Singles(1)[0];
            lo.Unlock(single, false);
            lo.Equip(0, single);
            Assert.AreSame(single, lo.SkillAt(0));
            for (int i = 0; i < PlayerLoadout.SlotCount; i++)
                Assert.IsFalse(PlayerLoadout.InSet(lo.SkillAt(i)), "no set member may stay after a single mantra breaks the set");
        }
    }
}
