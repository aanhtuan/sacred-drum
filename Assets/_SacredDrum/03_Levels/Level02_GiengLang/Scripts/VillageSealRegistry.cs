using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public enum WellSealId
    {
        None = 0,
        XoayThuy = 1,
        LienHoa = 2,
        NhatCo = 3
    }

    public sealed class VillageSealRegistry : MonoBehaviour
    {
        public static VillageSealRegistry Instance { get; private set; }

        [SerializeField] private Sprite iconXoayThuy;
        [SerializeField] private Sprite iconLienHoa;
        [SerializeField] private Sprite iconNhatCo;

        private readonly bool[] owned = new bool[4];
        private readonly bool[] placed = new bool[4];

        internal void DealSeals()
        {
            // Deal once after spawning the patrols. Retries keep the same carriers.
            var guards = Array.FindAll(FindObjectsByType<WaterSpiritGuard>(FindObjectsSortMode.None),
                guard => guard.Village && guard.gameObject.scene == gameObject.scene);
            WellSealId[] seals = { WellSealId.XoayThuy, WellSealId.LienHoa, WellSealId.NhatCo };
            var groups = new WaterSpiritGuard[seals.Length][];
            for (int i = 0; i < groups.Length; i++)
            {
                var region = (WaterSpiritGuard.VillageRegion)i;
                groups[i] = Array.FindAll(guards, guard => guard.Region == region);
                if (groups[i].Length != 4)
                {
                    Debug.LogError($"Expected four village spirits in {region}, found {groups[i].Length}.", this);
                    return;
                }
            }

            for (int i = 0; i < groups.Length; i++)
            {
                int pick = UnityEngine.Random.Range(i, seals.Length);
                (seals[i], seals[pick]) = (seals[pick], seals[i]);
                var group = groups[i];
                var chosen = group[UnityEngine.Random.Range(0, group.Length)];
                foreach (var guard in group)
                {
                    guard.TryGetComponent<SealGuardian>(out var carrier);
                    if (guard == chosen)
                    {
                        if (!carrier) carrier = guard.gameObject.AddComponent<SealGuardian>();
                        carrier.Configure(seals[i]);
                    }
                    else if (carrier)
                    {
                        carrier.Configure(WellSealId.None);
                        Destroy(carrier);
                    }
                }
            }
        }

        public event Action Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool HasSeal(WellSealId id) => id == WellSealId.None || owned[(int)id];
        public bool IsPlaced(WellSealId id) => id != WellSealId.None && placed[(int)id];

        public bool GrantSeal(WellSealId id)
        {
            if (id == WellSealId.None || owned[(int)id]) return false;
            owned[(int)id] = true;
            Changed?.Invoke();
            return true;
        }

        public void MarkPlaced(WellSealId id)
        {
            if (id == WellSealId.None) return;
            placed[(int)id] = true;
            Changed?.Invoke();
        }

        public static string SealDisplayName(WellSealId id) => id switch
        {
            WellSealId.XoayThuy => "Ấn Xoáy Thủy",
            WellSealId.LienHoa => "Ấn Liên Hoa",
            WellSealId.NhatCo => "Ấn Nhật Cổ",
            _ => ""
        };

        internal Sprite GetIcon(WellSealId id) => id switch
        {
            WellSealId.XoayThuy => iconXoayThuy,
            WellSealId.LienHoa => iconLienHoa,
            WellSealId.NhatCo => iconNhatCo,
            _ => null
        };

    }
}
