using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SoulRequiem.Core;

namespace SoulRequiem.Gameplay
{
    /// <summary>
    /// "Sanctuary Bell" — "Mantras of the Ear" set, slot II (defence). A stained-glass dome with a golden bell on top rises where Ren stands
    /// (PixelLab sk_ear_bell_rise -> sk_ear_bell loop -> sk_ear_bell_shatter) and stays there for <see cref="duration"/> s, radius <see cref="radius"/> u:
    ///   • every hostile bullet entering it is REFLECTED back the way it came, <see cref="reflectMul"/> times stronger, hitting only enemies (BulletWard);
    ///   • while Ren stands inside, hits on him are cut by <see cref="damageCut"/> (Health.Guard, refreshed every frame).
    /// When it ends the dome shatters and shoves normal enemies inside it outward (bosses are not moved).
    /// Every dome frame is drawn twice so Ren reads as standing INSIDE the glass (see SpawnDome):
    ///   • back copy just under Ren (floor rings, far glass, bell) at full strength;
    ///   • front copy just over Ren at <see cref="glassVeil"/> alpha - the near glass he is seen through.
    ///     The veil fades out while Ren has walked out in FRONT of the dome (south of its centre), where no glass lies between him and the camera.
    /// Uses: BulletWard (Projectile / HallBullet / DuoBullet), Health.Guard.
    /// </summary>
    [CreateAssetMenu(menuName = "Soul Requiem/Skill/Sanctuary Bell", fileName = "EarBell")]
    public class SanctuaryBellSkill : SkillDefinition
    {
        public override string Kind => "Area - Ward";
        public override void Stats(List<KeyValuePair<string, string>> o)
        {
            Stat(o, "Duration", Secs(duration));
            Stat(o, "Radius", Tiles(radius));
            Stat(o, "Bullets", "reflected, x" + reflectMul.ToString("0.#") + " damage");
            Stat(o, "Inside", "-" + Pct(damageCut) + " damage taken");
        }

        public float duration = 5f;
        public float radius = 1.1f;
        public float reflectMul = 2f;
        [Tooltip("Share of incoming damage removed while Ren is inside (0.3 = -30%).")]
        public float damageCut = 0.3f;
        [Tooltip("Shove given to normal enemies inside when the dome shatters (u/s).")]
        public float shatterPush = 3f;
        public float castLock = 0.35f;
        [Tooltip("Dome art radius is 1.01 u at scale 1.")]
        public float vfxScalePerUnit = 0.99f;
        [Tooltip("Alpha of the dome copy drawn over Ren, so he looks to stand behind the near glass (0 = no veil).")]
        [Range(0f, 1f)] public float glassVeil = 0.42f;

        // One dome animation as a back/front pair around Ren's sorting order. Front copy is skipped when glassVeil is 0.
        struct DomePair
        {
            public SpriteVfx back, front;
            public void Looping(float s) { if (back != null) back.Looping(s); if (front != null) front.Looping(s); }
            public void Stop() { if (back != null) back.Stop(); if (front != null) front.Stop(); }
            public bool Alive => back != null;
        }

        DomePair SpawnDome(string name, Vector2 c, float scale, int layer, int playerOrder, float fps)
        {
            var d = new DomePair { back = SpriteVfx.Spawn(name, c, scale, layer, playerOrder - 1, false, fps, false) };
            if (d.back != null && glassVeil > 0.001f)
            {
                d.front = SpriteVfx.Spawn(name, c, scale, layer, playerOrder + 1, false, fps, false);
                if (d.front != null) d.front.Tint(new Color(1f, 1f, 1f, glassVeil));
            }
            return d;
        }

        public override IEnumerator Cast(PlayerCombat p, Action cancel)
        {
            p.LockActions(castLock);
            p.PlayVeilCast();
            Vector2 c = p.transform.position;
            int layer = p.VfxLayer, playerOrder = p.PlayerOrder;
            float scale = radius * vfxScalePerUnit;
            SpawnDome("sk_ear_bell_rise", c, scale, layer, playerOrder, 16f);
            Sfx.Play("bell_toll_1", c, 0.8f);
            p.RaiseSkillCast(c, radius);
            float end = Time.time + duration;
            float loopAt = Time.time + 0.6f;
            DomePair dome = default;
            var h = p.Health;
            float nextPing = 0f;
            float veil = glassVeil;
            while (Time.time < end && p != null && h != null && !h.IsDead)
            {
                if (!dome.Alive && Time.time >= loopAt)
                {
                    dome = SpawnDome("sk_ear_bell", c, scale, layer, playerOrder, 12f);
                    dome.Looping(end - Time.time);
                }
                BulletWard.Reflect(c, radius, reflectMul, at =>
                {
                    SpriteVfx.Spawn("sk_ear_bell_ping", at, 1f, layer, playerOrder + 3, false, 18f, false);
                    if (Time.time >= nextPing) { nextPing = Time.time + 0.08f; Sfx.Play("hymn_pop", at, 0.6f); }
                });
                Vector2 ren = p.transform.position;
                bool inside = (ren - c).sqrMagnitude <= radius * radius;
                if (inside) h.Guard(1f - damageCut, 0.12f);
                veil = Mathf.MoveTowards(veil, inside || ren.y > c.y ? glassVeil : 0f, Time.deltaTime * 3f);
                if (dome.front != null) dome.front.Tint(new Color(1f, 1f, 1f, veil));
                yield return null;
            }
            dome.Stop();
            SpawnDome("sk_ear_bell_shatter", c, scale, layer, playerOrder, 16f);
            Sfx.Play("glass_break_1", c, 0.8f);
            foreach (var ai in SkillKit.EnemiesIn(c, radius))
            {
                if (ai.Health.ImmuneToCrowdControl) continue;
                Vector2 away = (Vector2)ai.transform.position - c;
                ai.Health.AddImpulse((away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up) * shatterPush);
            }
        }
    }
}
