using NUnit.Framework;
using SoulRequiem.Gameplay;
using UnityEngine;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// Healing flasks: the design caps Ren at PlayerCombat.MaxFlaskSlots (4). Covers chest / scroll slot rewards, pickups when full,
    /// resting, and old saves that still hold more slots than the cap.
    /// </summary>
    public class FlaskTests
    {
        private GameObject go;
        private PlayerCombat kit;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Flask Test");
            kit = go.AddComponent<PlayerCombat>();      // Awake does not run in Edit mode: only the flask fields are used
            kit.maxPotions = 3;
            kit.SetPotions(3);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void Cap_is_four()
        {
            Assert.AreEqual(4, PlayerCombat.MaxFlaskSlots);
        }

        [Test]
        public void Extra_slot_fills_the_new_flask()
        {
            kit.AddFlaskSlots(1);
            Assert.AreEqual(4, kit.maxPotions);
            Assert.AreEqual(4, kit.Potions);
        }

        [Test]
        public void Slots_never_exceed_the_cap()
        {
            kit.AddFlaskSlots(5);
            Assert.AreEqual(PlayerCombat.MaxFlaskSlots, kit.maxPotions);
            Assert.LessOrEqual(kit.Potions, PlayerCombat.MaxFlaskSlots);
        }

        [Test]
        public void Adding_flasks_never_overfills()
        {
            kit.SetPotions(1);
            kit.AddPotion(10);
            Assert.AreEqual(kit.maxPotions, kit.Potions);
            Assert.IsTrue(kit.FlasksFull);
        }

        [Test]
        public void Resting_refills_to_the_slot_count()
        {
            kit.SetPotions(0);
            kit.RefillPotions();
            Assert.AreEqual(3, kit.Potions);
        }

        [Test]
        public void Old_save_with_five_slots_is_clamped_on_refill()
        {
            kit.maxPotions = 5;
            kit.RefillPotions();
            Assert.AreEqual(PlayerCombat.MaxFlaskSlots, kit.maxPotions);
            Assert.AreEqual(PlayerCombat.MaxFlaskSlots, kit.Potions);
        }

        [Test]
        public void Zero_or_negative_slot_reward_does_nothing()
        {
            kit.AddFlaskSlots(0);
            kit.AddFlaskSlots(-2);
            Assert.AreEqual(3, kit.maxPotions);
        }
    }
}
