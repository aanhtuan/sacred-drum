using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed partial class FieldInventory
    {
        private float furyUntil, waterUntil, regenUntil, poisonUntil, poisonTick, healTick;
        private float shield, shell, shellReady, stoneReady, fangReady, coreReady;
        private int attacks;
        private bool revived;
        public float Shield => shield + shell;
        internal float PoisonRemaining => Mathf.Max(0, poisonUntil - Time.time);
        internal float FuryRemaining => Mathf.Max(0, furyUntil - Time.time);
        internal float WaterRemaining => Mathf.Max(0, waterUntil - Time.time);
        internal float RegenRemaining => Mathf.Max(0, regenUntil - Time.time);
        public bool Revived => revived;
        private float SkillCooldown => IsEquipped(FieldItem.SilverBell) ? .9f : 1f;
        private float SkillPower => IsEquipped(FieldItem.WaterCore) ? 1.15f : 1f;
        internal float Pierce => IsEquipped(FieldItem.Pierce) ? .15f : 0f;

        internal float ResolveDamage(int amount, bool water)
        {
            float rate = DamageTakenMultiplier;
            if (water && Time.time < waterUntil) rate *= .6f;
            if (water && IsEquipped(FieldItem.FishScale)) rate *= .75f;
            float damage = Mathf.Max(1, Mathf.RoundToInt(amount * rate));
            if (IsEquipped(FieldItem.ShieldStone) && Time.time >= stoneReady)
            {
                shield = Mathf.Round(PlayerMaxHealth * .15f);
                stoneReady = Time.time + 20;
            }
            float used = Mathf.Min(shield, damage);
            shield -= used;
            damage -= used;
            used = Mathf.Min(shell, damage);
            shell -= used;
            return damage - used;
        }

        internal float AfterDamage(float remaining)
        {
            if (remaining <= 0)
            {
                poisonUntil = regenUntil = shield = shell = 0;
                if (revived || Count(FieldItem.Revive) == 0) return 0;
                revived = true;
                counts[(int)FieldItem.Revive]--;
                HitEffect.Create(transform.position, Color.yellow, false);
                Changed?.Invoke();
                return PlayerMaxHealth * .3f;
            }
            if (IsEquipped(FieldItem.CrabShell) && remaining < PlayerMaxHealth * .25f && Time.time >= shellReady)
            {
                shell = Mathf.Round(PlayerMaxHealth * .25f);
                shellReady = Time.time + 45;
            }
            return remaining;
        }

        internal void ClearPoison() => poisonUntil = poisonTick = 0;

        internal void Poison()
        {
            poisonUntil = Time.time + 3;
            poisonTick = Time.time + 1;
        }

        private void Update()
        {
            if (InFinale || GameplayFlow.IsFrozen || IsPlayerDead || !Level1Manager.CanPlay) return;
            CampaignRun.Current.seconds += Time.deltaTime;
            if (healTick > 0 && healTick <= regenUntil && Time.time >= healTick)
            {
                healTick += 1;
                HealPlayer(PlayerMaxHealth * .05f);
            }
            if (poisonTick > 0 && poisonTick <= poisonUntil && Time.time >= poisonTick)
            {
                poisonTick += 1;
                if (health) health.TakeDamage(3);
                else if (wellHealth) wellHealth.TakeDamage(3);
            }
        }

        internal void OnWeaponHit(EnemyHealth target, bool critical)
        {
            float amount = FangPoison(critical);
            if (amount > 0) target.ApplyPoison(amount);
        }

        internal float FangPoison(bool critical)
        {
            if (!critical || !IsEquipped(FieldItem.RatFang) || Time.time < fangReady) return 0;
            fangReady = Time.time + 8 * SkillCooldown;
            return StaffDamage * .2f * SkillPower;
        }

        internal float FifthHitBonus()
        {
            if (++attacks % 5 != 0) return 0;
            float bonus = Weapon == FieldItem.WaterSword ? .75f : Weapon == FieldItem.SpiritSword ? 1f : 0;
            if (IsEquipped(FieldItem.ThunderRing)) bonus += .5f;
            if (IsEquipped(FieldItem.WaterCore) && Time.time >= coreReady)
            {
                coreReady = Time.time + 10 * SkillCooldown;
                bonus += .8f;
            }
            return StaffDamage * bonus * SkillPower;
        }

        internal void ReleaseWave(Vector2 center, float damage)
        {
            if (damage <= 0) return;
            HitEffect.Create(center, Color.cyan, false);
            if (courtyard) courtyard.TryWave(center, damage);
            foreach (var target in Nearby(center, 1.65f))
                target.TakeStaffDamage(damage, Vector2.zero);
        }

        private bool ActivateCharm(FieldItem id)
        {
            const float range = 2.6f;
            float damage = 2 * StaffDamage * SkillPower;
            bool hit = courtyard && courtyard.TryCharm(id, damage, range);
            Vector2 center = transform.position;
            foreach (var target in Nearby(center, range))
            {
                if (id == FieldItem.BindingCharm)
                    hit |= target.TryStun(target.IsBoss ? .5f : 2f);
                else
                    hit |= target.TakeStaffDamage(damage, Vector2.zero, fromCharm: true) > 0;
            }
            if (hit) HitEffect.Create(center, id == FieldItem.FireCharm ? Color.red : Color.magenta, false);
            return hit;
        }

        private IEnumerable<EnemyHealth> Nearby(Vector2 center, float radius)
        {
            var seen = new HashSet<EnemyHealth>();
            foreach (var col in Physics2D.OverlapCircleAll(center, radius))
            {
                var target = col.GetComponentInParent<EnemyHealth>();
                if (target && !target.IsDead && seen.Add(target) &&
                    CombatSight.IsClear(transform.position, col.bounds.center, gameObject, target.gameObject))
                    yield return target;
            }
        }
    }
}
