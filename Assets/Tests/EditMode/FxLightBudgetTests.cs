using NUnit.Framework;
using SoulRequiem.Gameplay;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// FxLightBudget caps short-lived effect lights in boss fights (frame cost on the integrated GPU + screen recording).
    /// Pins the counting rules: each pool stops at its Max, a release frees exactly one slot, the two pools are independent.
    /// </summary>
    public class FxLightBudgetTests
    {
        private static void Drain(FxLightBudget.Kind k) { while (FxLightBudget.Live(k) > 0) FxLightBudget.Release(k); }

        [Test]
        public void Pool_stops_at_its_max_and_a_release_frees_one_slot()
        {
            var k = FxLightBudget.Kind.Flash;
            Drain(k);
            for (int i = 0; i < FxLightBudget.Max[(int)k]; i++) Assert.IsTrue(FxLightBudget.Take(k));
            Assert.IsFalse(FxLightBudget.Take(k));
            FxLightBudget.Release(k);
            Assert.IsTrue(FxLightBudget.Take(k));
            Assert.IsFalse(FxLightBudget.Take(k));
            Drain(k);
        }

        [Test]
        public void Bullet_glows_never_use_up_the_flash_pool()
        {
            Drain(FxLightBudget.Kind.Flash); Drain(FxLightBudget.Kind.Bullet);
            for (int i = 0; i < FxLightBudget.Max[1] + 5; i++) FxLightBudget.Take(FxLightBudget.Kind.Bullet);
            Assert.IsTrue(FxLightBudget.Take(FxLightBudget.Kind.Flash));
            Drain(FxLightBudget.Kind.Flash); Drain(FxLightBudget.Kind.Bullet);
        }

        [Test]
        public void Release_never_goes_below_zero()
        {
            var k = FxLightBudget.Kind.Bullet;
            Drain(k);
            FxLightBudget.Release(k);
            Assert.AreEqual(0, FxLightBudget.Live(k));
        }
    }
}
