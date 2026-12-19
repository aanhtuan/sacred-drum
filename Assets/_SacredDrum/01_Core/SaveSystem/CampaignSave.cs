using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    public sealed partial class FieldInventory
    {
        [Serializable]
        internal sealed class CheckpointData
        {
            public string point;
            public int seals, placed;
            public bool gate, ratDead, crabDead;
            public string[] lamps, chests, groups;
            public Vector3 keyPosition;
            public int rewards;
            public bool revived;
            public float rest;
        }

        internal static CheckpointData LoadedPoint { get; private set; }

        [Serializable]
        private sealed class SaveData
        {
            public int version, map, lives, shards;
            public DrumFragmentId fragments;
            public CampaignRun run;
            public CarryOverData bag;
            public float savedAt;
            public CheckpointData checkpoint;

            public bool Valid()
            {
                int size = FieldItemCatalog.Items.Count;
                if (version != 1 || map is < 0 or > 2 || !Application.CanStreamedLevelBeLoaded(map) ||
                    map == 0 && (checkpoint == null || fragments != DrumFragmentId.None) ||
                    map == 1 && fragments != DrumFragmentId.CanhDong && !(checkpoint != null && fragments == DrumFragmentId.Both) ||
                    map == 2 && fragments != DrumFragmentId.Both ||
                    lives < 1 || lives > SoulLives.Maximum || shards < 0 || shards >= SoulLives.ShardsPerLife ||
                    run == null || run.score < 0 || run.deaths < 0 || run.kills < 0 || run.bosses < 0 ||
                    !(run.seconds >= 0 && run.seconds < float.MaxValue) || !(savedAt >= 0 && savedAt < float.MaxValue) ||
                    bag == null || bag.counts?.Length != size || bag.cooldowns?.Length != size ||
                    bag.equipped == null || bag.equipped.Count > FieldItemCatalog.EquipmentSlots ||
                    bag.gold < 0 || !(bag.hp > 0 && bag.hp < float.MaxValue)) return false;

                bool Owned(int id, FieldItemKind kind) => id >= 0 && id < size &&
                    bag.counts[id] > 0 && FieldItemCatalog.Get((FieldItem)id).Kind == kind;
                if (!Owned((int)bag.weapon, FieldItemKind.Weapon) ||
                    bag.armorId != -1 && !Owned(bag.armorId, FieldItemKind.Armor)) return false;
                foreach (var item in bag.equipped)
                    if (!Owned((int)item, FieldItemKind.Equipment)) return false;
                return Array.TrueForAll(bag.counts, n => n >= 0);
            }

            // Timers use the play session clock. Rebase only live deadlines on a cold load.
            public void RestoreTimers()
            {
                float Rebase(float value) => value > savedAt ? Time.time + (value - savedAt) : 0;
                for (int i = 0; i < bag.cooldowns.Length; i++) bag.cooldowns[i] = Rebase(bag.cooldowns[i]);
                bag.ward = Rebase(bag.ward);
                bag.tea = Rebase(bag.tea);
                bag.fury = Rebase(bag.fury);
                bag.water = Rebase(bag.water);
                bag.regen = Rebase(bag.regen);
                bag.poison = Rebase(bag.poison);
                bag.poisonTick = Rebase(bag.poisonTick);
                bag.healTick = Rebase(bag.healTick);
                bag.shellReady = Rebase(bag.shellReady);
                bag.stoneReady = Rebase(bag.stoneReady);
                bag.fangReady = Rebase(bag.fangReady);
                bag.coreReady = Rebase(bag.coreReady);
            }
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, "campaign-v1.json");
        private static SaveData pending;
        private static bool checkedSave;
        internal static bool NeedsTitle => !checkedSave && Level1Manager.Instance;
        internal static string SavedName => pending?.run.Name;
        internal static void ReturnToTitle()
        {
            ResetMenu();
            CampaignRun.Reset();
            SceneManager.LoadSceneAsync(0);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMenu()
        {
            LoadedPoint = null;
            checkedSave = false;
            pending = null;
        }

        internal static void SaveMap(FieldInventory inventory, int map)
        {
            LoadedPoint = null;
            SaveCarryOver(inventory);
            WriteSave(map, carryOver, null);
        }

        internal bool SaveCheckpoint(string point, CheckpointRest rest)
        {
            if (IsPlayerDead) return false;
            int map = gameObject.scene.buildIndex;
            var state = new CheckpointData
            {
                point = point, rest = rest.SecondsLeft, revived = Revived,
                rewards = CampaignRun.Current.RewardedKills,
                groups = FindObjectsByType<EncounterGroup>().Where(g => g.State == EncounterState.Completed)
                    .Select(g => g.name).ToArray()
            };
            if (map == 0)
            {
                state.lamps = FindObjectsByType<Lamp>().Where(l => l.IsLit).Select(l => l.name).ToArray();
                state.gate = Level1Manager.Instance.GateOpen;
                state.ratDead = Count(FieldItem.RatFang) > 0;
                var key = FindAnyObjectByType<LevelKey>();
                if (key) state.keyPosition = key.transform.position;
            }
            if (map == 1)
            {
                var registry = VillageSealRegistry.Instance;
                for (int i = 1; i <= 3; i++)
                {
                    if (registry.HasSeal((WellSealId)i)) state.seals |= 1 << i;
                    if (registry.IsPlaced((WellSealId)i)) state.placed |= 1 << i;
                }
                state.crabDead = Count(FieldItem.WaterJade) > 0;
                state.chests = FindObjectsByType<VillageRelicChest>(FindObjectsInactive.Include)
                    .Where(chest => chest.Opened).Select(chest => chest.name).ToArray();
            }
            // A checkpoint snapshot must not overwrite the map-entry bag used for Game Over.
            return WriteSave(map, Snapshot(this, true), state);
        }

        private static bool WriteSave(int map, CarryOverData snapshot, CheckpointData point)
        {
            var data = new SaveData
            {
                version = 1, map = map, lives = SoulLives.Lives, shards = SoulLives.Shards,
                fragments = DrumFragments.Collected, run = CampaignRun.Current,
                bag = snapshot, checkpoint = point, savedAt = Time.time
            };
            return data.Valid() && Persist(data);
        }

        private static bool Persist(SaveData data)
        {
            try
            {
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(SavePath)) File.Replace(temp, SavePath, null);
                else File.Move(temp, SavePath);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Không lưu được hành trình: " + e.Message); return false; }
        }

        private const string CompletedKey = "HonTrong.CompletedJourney";

        internal static bool IsSavedJourney(string id) => File.Exists(SavePath) &&
            JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath))?.run?.journeyId == id;

        internal static void CompleteJourney(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            LoadedPoint = null;
            pending = null;
            // A read-only checkpoint must not become resumable if deletion fails.
            PlayerPrefs.SetString(CompletedKey, id);
            PlayerPrefs.Save();
            try
            {
                if (IsSavedJourney(id)) File.Delete(SavePath);
            }
            catch (Exception) { Debug.LogWarning("Không xóa được bản lưu đã hoàn thành."); }
        }

        internal static int ResumeMap()
        {
            if (checkedSave || !Level1Manager.Instance) return -1;
            checkedSave = true;
            try
            {
                if (!File.Exists(SavePath)) return -1;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (data == null || !data.Valid()) return -1;
                if (!Guid.TryParse(data.run.journeyId, out var id) || id == Guid.Empty)
                {
                    // Stable even if the file is temporarily read-only.
                    using var hash = System.Security.Cryptography.SHA256.Create();
                    var bytes = hash.ComputeHash(File.ReadAllBytes(SavePath));
                    Array.Resize(ref bytes, 16);
                    data.run.journeyId = new Guid(bytes).ToString();
                    Persist(data);
                }
                if (CampaignRun.HasReceipt(data.run.journeyId) || data.run.journeyId == PlayerPrefs.GetString(CompletedKey, "") ||
                    CampaignBoard.Read().rows.Exists(r => r.journeyId == data.run.journeyId)) return -1;
                pending = data;
                return data.map;
            }
            catch (Exception e) { Debug.LogWarning("Không đọc được hành trình: " + e.Message); return -1; }
        }

        internal static void Resume()
        {
            if (pending == null) return;
            var data = pending;
            pending = null;
            data.RestoreTimers();
            LoadedPoint = data.checkpoint;
            carryOver = data.bag;
            SoulLives.Restore(data.lives, data.shards);
            DrumFragments.Reset();
            DrumFragments.Record(data.fragments);
            CampaignRun.BeginMap(data.run);
            SceneManager.LoadSceneAsync(data.map);
        }

        internal static void NewJourney()
        {
            checkedSave = true;
            pending = null;
            LoadedPoint = null;
            ResetCarryOver();
            CampaignRun.Reset();
            SoulLives.Reset();
            DrumFragments.Reset();
            try { File.Delete(SavePath); }
            catch (Exception e) { Debug.LogWarning("Không xóa được bản lưu: " + e.Message); }
        }
    }
}
