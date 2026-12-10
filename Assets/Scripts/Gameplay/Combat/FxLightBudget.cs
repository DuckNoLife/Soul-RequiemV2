using UnityEngine;

namespace SoulRequiem.Gameplay
{
    /// <summary>
    /// CAP ON SHORT-LIVED EFFECT LIGHTS (Light2D) during boss fights.
    /// Every URP 2D light is drawn again into the light textures each frame; a bullet-hell burst (Absalom orb rings, Vessel fire, impact flashes)
    /// could stack 30+ extra point lights at once. On the integrated GPU the game runs on (Intel UHD 630), that frame cost spikes, and a screen
    /// recorder (OBS) sharing the same GPU drops frames first. The cap keeps the heaviest moments light; the sprites themselves are unlit, so
    /// bullets and bursts stay fully visible — only the coloured glow on the floor is skipped for the extras.
    /// Two pools so long-lived bullet glows can never starve impact flashes:
    ///   Flash  - BossJuice.Light with a fade (BossJuice.Flash / Impact), AbsalomHallMechanism.FlashLight.
    ///   Bullet - HallBullet.Glow (Absalom lances / orbs, Vessel fire, Acolyte orbs).
    /// Persistent designed lights (lamps, eyes, zone glows: BossJuice.Light with seconds &lt;= 0) are NOT capped.
    /// Usage: if (!FxLightBudget.TryTake(host, kind)) skip / disable the light. The slot frees itself when `host` is destroyed.
    /// Numbers for the test panel (F1): Live(kind), Skipped.
    /// </summary>
    public static class FxLightBudget
    {
        public enum Kind { Flash = 0, Bullet = 1 }
        public static readonly int[] Max = { 8, 8 };
        private static readonly int[] live = new int[2];
        public static int Skipped { get; private set; }

        public static int Live(Kind k) => live[(int)k];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { live[0] = live[1] = 0; Skipped = 0; }

        /// <summary>Reserve one light slot for `host` (freed when host is destroyed). false = budget full, do not light it.</summary>
        public static bool TryTake(GameObject host, Kind k)
        {
            if (host == null || !Take(k)) return false;
            host.AddComponent<FxLightSlot>().kind = k;
            return true;
        }

        /// <summary>Counting only (no GameObject) — used by TryTake and the EditMode tests.</summary>
        public static bool Take(Kind k)
        {
            int i = (int)k;
            if (live[i] >= Max[i]) { Skipped++; return false; }
            live[i]++;
            return true;
        }

        public static void Release(Kind k) { int i = (int)k; live[i] = Mathf.Max(0, live[i] - 1); }
    }

    /// <summary>Marker on a light's host: gives its FxLightBudget slot back when the host is destroyed (same file pattern as JuiceFade in BossJuice.cs).</summary>
    public sealed class FxLightSlot : MonoBehaviour
    {
        public FxLightBudget.Kind kind;
        private void OnDestroy() => FxLightBudget.Release(kind);
    }
}
