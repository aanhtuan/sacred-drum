using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SacredDrum.Gameplay
{
    public sealed partial class FieldInventory : MonoBehaviour
    {
        public const int FarmGold = 12;
        internal const string ShopBlockedMessage = "Không thể mở Cửa hàng khi đang giao tranh với Boss";

        [Serializable]
        private sealed class CarryOverData
        {
            public int gold;
            public float hp;
            public FieldItem weapon;
            public int armorId;
            public float[] cooldowns;
            public float ward, tea, fury, water, poison, regen, poisonTick, healTick;
            public int attacks;
            public float shield, shell, shellReady, stoneReady, fangReady, coreReady;
            public int[] counts;
            public List<FieldItem> equipped;
        }

        private static CarryOverData carryOver;

        private readonly int[] counts = new int[FieldItemCatalog.Items.Count];
        private readonly float[] readyAt = new float[FieldItemCatalog.Items.Count];
        private readonly List<FieldItem> equipped = new(FieldItemCatalog.EquipmentSlots);
        private PlayerHealth health;
        private PlayerHealthAndScore wellHealth;
        private AshRatKeykeeper boss;
        private DrumGuardianBoss drumBoss;
        private DinhLangEncounter courtyard;
        private int misses;
        private float wardUntil, teaUntil;

        public event Action Changed;
        private string feedback;
        private float feedbackUntil;
        internal string Feedback => Time.unscaledTime < feedbackUntil ? feedback : null;
        internal void Notify(string text)
        {
            feedback = text;
            feedbackUntil = Time.unscaledTime + 2.6f;
        }
        public int Gold { get; private set; }
        public IReadOnlyList<FieldItem> Equipped => equipped;
        public bool HasTempleKey => Count(FieldItem.TempleKey) > 0;
        internal bool InFinale => courtyard && courtyard.InFinale;
        public bool IsShopBlocked => InFinale || (boss && boss.IsInCombat) || (drumBoss && drumBoss.IsInCombat) || (courtyard && courtyard.IsBossActive);
        public bool IsPlayerDead => health ? health.IsDead : wellHealth && wellHealth.currentHP <= 0;
        internal int DisplayedHealth => health ? health.CurrentHealth : wellHealth ? wellHealth.currentHP : 0;
        public int PlayerMaxHealth => health ? health.MaxHealth : wellHealth ? wellHealth.EffectiveMaxHP : 100;
        public float PlayerHealthRemaining => health ? health.HealthRemaining : wellHealth ? wellHealth.PreciseHP : 0f;
        public float WardRemaining => Mathf.Max(0f, wardUntil - Time.time);
        public float TeaRemaining => Mathf.Max(0f, teaUntil - Time.time);
        public FieldItem Weapon { get; private set; } = FieldItem.WoodStaff;
        public FieldItem? Armor { get; private set; }
        private FieldItemCatalog.Entry ArmorData => Armor.HasValue ? FieldItemCatalog.Get(Armor.Value) : null;
        private float Power => (Time.time < furyUntil ? 1.25f : 1f) *
            (IsEquipped(FieldItem.DemonFang) && PlayerHealthRemaining < PlayerMaxHealth * .3f ? 1.25f : 1f);
        public float StaffDamage => PlayerCombat.FieldStaffDamage * FieldItemCatalog.Get(Weapon).Amount * Power *
            (1f + EquippedValue(FieldItem.BronzeShard) * Count(FieldItem.BronzeShard)) *
            (IsEquipped(FieldItem.RatFang) ? 1.2f : 1f);
        public int BonusHealth => Mathf.RoundToInt(EquippedValue(FieldItem.VitalStone) + (ArmorData?.Amount ?? 0)) +
            (IsEquipped(FieldItem.Belt) ? 50 : 0) + (IsEquipped(FieldItem.CrabShell) ? 60 : 0);
        public float DamageTakenMultiplier => (1f - EquippedValue(FieldItem.VitalStone, true)) *
            (1f - (ArmorData?.Secondary ?? 0)) * (IsEquipped(FieldItem.DiamondSeal) ? .85f : 1f) *
            (IsEquipped(FieldItem.CrabShell) ? .8f : 1f) *
            (WardRemaining > 0f ? 1f - FieldItemCatalog.Get(FieldItem.Ward).Amount : 1f);
        public float MoveMultiplier => (ArmorData?.MoveSpeed ?? 1f) * (1f + EquippedValue(FieldItem.WindFeather) +
            (TeaRemaining > 0f ? FieldItemCatalog.Get(FieldItem.HerbalTea).Amount : 0f));
        public float AttackRate => FieldItemCatalog.Get(Weapon).Secondary *
            (1f + EquippedValue(FieldItem.WindFeather, true) + (IsEquipped(FieldItem.ThunderRing) ? .1f : 0f));
        public float Lifesteal => EquippedValue(FieldItem.BloodSeal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetCarryOver() => carryOver = null;

        public static void SaveCarryOver(FieldInventory source)
        {
            if (!source) return;
            carryOver = Snapshot(source, false);
        }

        private static CarryOverData Snapshot(FieldInventory source, bool checkpoint)
        {
            var savedCounts = new int[source.counts.Length];
            Array.Copy(source.counts, savedCounts, savedCounts.Length);
            if (!checkpoint) savedCounts[(int)FieldItem.TempleKey] = 0;
            var savedEquipped = new List<FieldItem>();
            foreach (var id in source.equipped)
                if (id != FieldItem.TempleKey) savedEquipped.Add(id);
            return new CarryOverData
            {
                gold = source.Gold, counts = savedCounts, equipped = savedEquipped,
                weapon = source.Weapon, armorId = source.Armor.HasValue ? (int)source.Armor.Value : -1, hp = source.PlayerHealthRemaining,
                cooldowns = (float[])source.readyAt.Clone(), ward = source.wardUntil, tea = source.teaUntil,
                fury = source.furyUntil, water = source.waterUntil, regen = source.regenUntil,
                poison = source.poisonUntil, poisonTick = source.poisonTick, healTick = source.healTick,
                attacks = source.attacks, shield = source.shield, shell = source.shell,
                shellReady = source.shellReady, stoneReady = source.stoneReady, fangReady = source.fangReady, coreReady = source.coreReady
            };
        }

        private void Awake()
        {
            SoulLives.BeginScene();
            counts[(int)FieldItem.WoodStaff] = 1;
            health = GetComponent<PlayerHealth>();
            wellHealth = GetComponent<PlayerHealthAndScore>();
            if (carryOver != null && (!health || LoadedPoint != null))
            {
                revived = LoadedPoint?.revived ?? false;
                Gold = carryOver.gold;
                Weapon = carryOver.weapon;
                Armor = carryOver.armorId < 0 ? null : (FieldItem)carryOver.armorId;
                Array.Copy(carryOver.cooldowns, readyAt, readyAt.Length);
                wardUntil = carryOver.ward; teaUntil = carryOver.tea;
                furyUntil = carryOver.fury; waterUntil = carryOver.water;
                regenUntil = carryOver.regen; poisonUntil = carryOver.poison;
                poisonTick = carryOver.poisonTick; healTick = carryOver.healTick;
                attacks = carryOver.attacks; shield = carryOver.shield; shell = carryOver.shell;
                shellReady = carryOver.shellReady; stoneReady = carryOver.stoneReady;
                fangReady = carryOver.fangReady; coreReady = carryOver.coreReady;
                Array.Copy(carryOver.counts, counts, Mathf.Min(counts.Length, carryOver.counts.Length));
                equipped.Clear();
                foreach (var id in carryOver.equipped)
                    if (Count(id) > 0 && equipped.Count < FieldItemCatalog.EquipmentSlots) equipped.Add(id);
            }
        }

        private void Start()
        {
            boss = FindAnyObjectByType<AshRatKeykeeper>();
            drumBoss = FindAnyObjectByType<DrumGuardianBoss>(FindObjectsInactive.Include);
            courtyard = FindAnyObjectByType<DinhLangEncounter>();
            if (LoadedPoint != null)
            {
                if (health && carryOver != null) health.LoadHealth(carryOver.hp);
                foreach (var group in FindObjectsByType<EncounterGroup>())
                    if (System.Array.IndexOf(LoadedPoint.groups ?? Array.Empty<string>(), group.name) >= 0)
                        group.RestoreCompleted();
            }
            if (wellHealth && carryOver != null) wellHealth.RestoreCampaignHealth(carryOver.hp);
            if (GetComponent<MinhSpriteAnimation>()) gameObject.AddComponent<MinhEquipmentVisual>();
        }

        public bool HealPlayer(float amount)
        {
            if (health) return health.TryHeal(amount);
            if (wellHealth) return wellHealth.TryHeal(amount);
            return false;
        }

        private void RefreshPlayerMaxHealth(int oldMax)
        {
            if (health) health.RefreshMaxHealth(oldMax);
            else if (wellHealth) wellHealth.RefreshMaxHealth(oldMax);
        }

        public int Count(FieldItem id) => counts[(int)id];
        public bool IsEquipped(FieldItem id) => id == Weapon || id == Armor || equipped.Contains(id);
        public bool Unlocked(FieldItem id) => id switch
        {
            FieldItem.IronSword or FieldItem.TwinBlades or FieldItem.BronzeSpear or FieldItem.Bamboo or FieldItem.BronzeArmor =>
                wellHealth || Count(FieldItem.RatFang) > 0,
            FieldItem.SealHammer or FieldItem.WaterSword or FieldItem.WaterArmor => courtyard || Count(FieldItem.WaterJade) > 0,
            FieldItem.SpiritSword or FieldItem.SpiritArmor => courtyard,
            _ => true
        };
        public bool CanBuy(FieldItem id) => Level1Manager.CanPlay && !IsPlayerDead && !IsShopBlocked &&
            Unlocked(id) && (FieldItemCatalog.Get(id).Kind == FieldItemKind.Recovery || Count(id) == 0) &&
            FieldItemCatalog.Get(id).Price > 0 && Gold >= FieldItemCatalog.Get(id).Price;

        // The bag pauses the world, but consumables keep cooling down on the same save clock.
        internal void TickBagCooldowns()
        {
            float paused = Time.unscaledDeltaTime - Time.deltaTime;
            if (paused <= 0f) return;
            for (int i = 0; i < readyAt.Length; i++)
                if (readyAt[i] > Time.time) readyAt[i] = Mathf.Max(Time.time, readyAt[i] - paused);
        }

        public float CooldownRemaining(FieldItem id) => (int)id < readyAt.Length
            ? Mathf.Max(0f, readyAt[(int)id] - Time.time) : 0f;

        public bool CanUse(FieldItem id)
        {
            if (!Level1Manager.CanPlay || IsPlayerDead || Count(id) == 0 || CooldownRemaining(id) > 0f) return false;
            if (id == FieldItem.Revive || id == FieldItem.WoodStaff && Weapon == id) return false;
            if (id == FieldItem.Antidote) return poisonUntil > Time.time;
            if (id == FieldItem.Incense) return PlayerHealthRemaining < PlayerMaxHealth;
            return FieldItemCatalog.Get(id).Kind switch
            {
                FieldItemKind.Recovery => id is not (FieldItem.SmallElixir or FieldItem.LargeElixir) ||
                    PlayerHealthRemaining < PlayerMaxHealth,
                FieldItemKind.Weapon or FieldItemKind.Armor => true,
                FieldItemKind.Equipment => IsEquipped(id) || equipped.Count < FieldItemCatalog.EquipmentSlots,
                _ => false,
            };
        }

        public bool Buy(FieldItem id)
        {
            if (!CanBuy(id)) return false;
            Gold -= FieldItemCatalog.Get(id).Price;
            counts[(int)id]++;
            Changed?.Invoke();
            return true;
        }

        public bool Use(FieldItem id)
        {
            if (!CanUse(id)) return false;
            var item = FieldItemCatalog.Get(id);
            if (item.Kind == FieldItemKind.Recovery)
            {
                if (!Consume(item)) return false;
            }
            else ToggleEquipment(id);
            Changed?.Invoke();
            return true;
        }

        private bool Consume(FieldItemCatalog.Entry item)
        {
            switch (item.Id)
            {
                case FieldItem.Antidote: poisonUntil = 0; break;
                case FieldItem.WaterWard: waterUntil = Time.time + item.Duration; break;
                case FieldItem.Fury: furyUntil = Time.time + item.Duration; break;
                case FieldItem.Incense:
                    regenUntil = Time.time + item.Duration;
                    healTick = Time.time + 1;
                    break;
                case FieldItem.FireCharm:
                case FieldItem.BindingCharm:
                    if (!ActivateCharm(item.Id)) return false;
                    break;
                case FieldItem.SmallElixir:
                case FieldItem.LargeElixir:
                    HealPlayer(PlayerMaxHealth * item.Amount);
                    break;
                case FieldItem.Ward:
                    wardUntil = Time.time + item.Duration;
                    break;
                case FieldItem.HerbalTea:
                    teaUntil = Time.time + item.Duration;
                    break;
            }
            counts[(int)item.Id]--;
            readyAt[(int)item.Id] = Time.time + item.Cooldown;
            return true;
        }

        private void ToggleEquipment(FieldItem id)
        {
            int oldMax = PlayerMaxHealth;
            if (FieldItemCatalog.Get(id).Kind == FieldItemKind.Weapon)
                Weapon = Weapon == id ? FieldItem.WoodStaff : id;
            else if (FieldItemCatalog.Get(id).Kind == FieldItemKind.Armor)
                Armor = Armor == id ? null : id;
            else if (!equipped.Remove(id)) equipped.Add(id);
            if (!IsEquipped(FieldItem.CrabShell)) shell = 0;
            if (!IsEquipped(FieldItem.ShieldStone)) shield = 0;
            if (oldMax != PlayerMaxHealth) RefreshPlayerMaxHealth(oldMax);
        }

        private float EquippedValue(FieldItem id, bool secondary = false)
        {
            if (!IsEquipped(id)) return 0f;
            var item = FieldItemCatalog.Get(id);
            return secondary ? item.Secondary : item.Amount;
        }

        public float StaffStrike(float roll, out float stun)
        {
            var gem = FieldItemCatalog.Get(FieldItem.ResonanceGem);
            bool critical = roll < EquippedValue(gem.Id);
            stun = critical ? gem.Stun : 0f;
            return StaffDamage * (critical ? gem.Secondary : 1f);
        }

        public void ReceiveLoot(int gold, FieldItem? item)
        {
            if (IsEquipped(FieldItem.AncientCoin)) gold = Mathf.RoundToInt(gold * 1.25f);
            Gold += Mathf.Max(0, gold);
            CampaignRun.Current.goldCollected += Mathf.Max(0, gold);
            string notice = gold > 0 ? $"Nhặt +{gold} vàng" : "";
            if (item is FieldItem id)
            {
                var data = FieldItemCatalog.Get(id);
                if (Count(id) < data.MaxStacks)
                {
                    counts[(int)id]++;
                    if (data.Kind == FieldItemKind.Equipment)
                    {
                        string gearNotice = "Nhặt: " + data.Name;
                        if (!IsEquipped(id))
                        {
                            if (equipped.Count < FieldItemCatalog.EquipmentSlots)
                            {
                                ToggleEquipment(id);
                                gearNotice = "Đã trang bị: " + data.Name;
                            }
                            else gearNotice = $"Đã cất {data.Name}";
                        }
                        notice = notice.Length == 0 ? gearNotice : notice + " · " + gearNotice;
                    }
                }
            }
            if (notice.Length > 0)
            {
                if (Level1Manager.Instance) Level1Manager.Instance.ShowMessage(notice);
                else Notify(notice);
            }
            Changed?.Invoke();
        }

        public FieldItem? RollGearDrop(float chance)
        {
            if (Count(FieldItem.BronzeShard) == 0) return FieldItem.BronzeShard;
            if (misses == 0 && Random.value >= chance) { misses++; return null; }
            misses = 0;
            if (Count(FieldItem.VitalStone) == 0) return FieldItem.VitalStone;

            int total = 0;
            foreach (var item in FieldItemCatalog.Items)
                if (Count(item.Id) < item.MaxStacks) total += item.DropWeight;
            if (total == 0) return null;
            int roll = Random.Range(0, total);
            foreach (var item in FieldItemCatalog.Items)
            {
                if (Count(item.Id) >= item.MaxStacks) continue;
                roll -= item.DropWeight;
                if (roll < 0) return item.Id;
            }
            return null;
        }
    }
}
