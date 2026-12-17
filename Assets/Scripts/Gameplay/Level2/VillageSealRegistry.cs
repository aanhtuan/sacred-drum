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

        private Sprite GetIcon(WellSealId id) => id switch
        {
            WellSealId.XoayThuy => iconXoayThuy,
            WellSealId.LienHoa => iconLienHoa,
            WellSealId.NhatCo => iconNhatCo,
            _ => null
        };

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || FieldInventoryView.IsOpen) return;
            var adventure = FindAnyObjectByType<GiengLangAdventure>();
            if (adventure && !adventure.IsExploring) return;

            const float slot = 38f;
            const float gap = 8f;
            float totalW = 3 * slot + 2 * gap + 16f;
            float x0 = 16f;
            float y0 = 64f;

            Color prev = GUI.color;
            GUI.color = new Color(.06f, .07f, .08f, .78f);
            GUI.DrawTexture(new Rect(x0, y0, totalW, slot + 14f), Texture2D.whiteTexture);

            WellSealId[] order = { WellSealId.XoayThuy, WellSealId.LienHoa, WellSealId.NhatCo };
            for (int i = 0; i < order.Length; i++)
            {
                var id = order[i];
                float sx = x0 + 8f + i * (slot + gap);
                float sy = y0 + 7f;
                bool has = HasSeal(id);
                bool done = IsPlaced(id);

                GUI.color = done ? new Color(1f, .84f, .32f, 1f) : has ? new Color(.58f, .92f, 1f, 1f) : new Color(.28f, .3f, .32f, .85f);
                GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, slot + 4f, slot + 4f), Texture2D.whiteTexture);
                GUI.color = new Color(.09f, .1f, .12f, 1f);
                GUI.DrawTexture(new Rect(sx, sy, slot, slot), Texture2D.whiteTexture);

                var sprite = GetIcon(id);
                if (sprite && sprite.texture)
                {
                    GUI.color = has ? Color.white : new Color(.45f, .45f, .45f, .35f);
                    GUI.DrawTexture(new Rect(sx + 3f, sy + 3f, slot - 6f, slot - 6f), sprite.texture);
                }
            }
            GUI.color = prev;
        }
    }
}
