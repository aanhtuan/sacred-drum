using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class HealthBarWorld : MonoBehaviour
    {
        [SerializeField] private float anchorHeight = 1.2f;
        [SerializeField] private float barWidth = 44f;
        private EnemyHealth enemy;
        private PlayerHealth player;
        private PlayerHealthAndScore wellPlayer;
        private DinhLangEncounter encounter;
        private SpriteRenderer visual;
        private bool fitSprite;
        private void Awake()
        {
            enemy = GetComponent<EnemyHealth>();
            player = GetComponent<PlayerHealth>();
            wellPlayer = GetComponent<PlayerHealthAndScore>();
            encounter = enemy || player || wellPlayer ? null : GetComponentInParent<DinhLangEncounter>();
            visual = GetComponentInChildren<SpriteRenderer>();
            fitSprite = wellPlayer || encounter || GetComponent<WaterSpiritGuard>();
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || FieldInventoryView.IsOpen || Camera.main == null) return;
            float current = enemy != null ? enemy.HealthRemaining : player != null ? player.CurrentHealth : 0;
            int max = enemy != null ? enemy.MaxHealth : player != null ? player.MaxHealth : 1;
            if (wellPlayer)
            {
                current = wellPlayer.currentHP;
                max = wellPlayer.EffectiveMaxHP;
            }
            if (encounter)
            {
                if (!encounter.IsBossActive) return;
                current = encounter.BossHealthRemaining;
                max = DinhLangEncounter.BossHealthMax;
            }
            if (current <= 0) return;
            Vector3 anchor = fitSprite && visual
                ? new Vector3(transform.position.x, visual.bounds.max.y + .16f, transform.position.z)
                : transform.position + Vector3.up * anchorHeight;
            Vector3 screen = Camera.main.WorldToScreenPoint(anchor);
            if (screen.z <= 0) return;
            float width = encounter ? 64f : barWidth;
            Rect back = new Rect(screen.x - width / 2f, Screen.height - screen.y - 6f, width, 6f);
            Color old = GUI.color;
            GUI.color = new Color(.08f, .06f, .08f);
            GUI.DrawTexture(back, Texture2D.whiteTexture);
            GUI.color = player || wellPlayer ? new Color(.3f, .9f, .5f) : new Color(.9f, .25f, .2f);
            GUI.DrawTexture(new Rect(back.x + 1, back.y + 1, (width - 2f) * current / Mathf.Max(1, max), 4), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
