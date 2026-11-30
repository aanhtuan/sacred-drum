using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class HealthBarWorld : MonoBehaviour
    {
        private EnemyHealth enemy;
        private PlayerHealth player;
        private void Awake() { enemy = GetComponent<EnemyHealth>(); player = GetComponent<PlayerHealth>(); }
        private void OnGUI()
        {
            if (Camera.main == null) return;
            int current = enemy != null ? enemy.CurrentHealth : player != null ? player.CurrentHealth : 0;
            int max = enemy != null ? enemy.MaxHealth : player != null ? player.MaxHealth : 1;
            if (current <= 0) return;
            Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
            if (screen.z <= 0) return;
            Rect back = new Rect(screen.x - 22, Screen.height - screen.y, 44, 6);
            Color old = GUI.color;
            GUI.color = new Color(.08f, .06f, .08f);
            GUI.DrawTexture(back, Texture2D.whiteTexture);
            GUI.color = player != null ? new Color(.3f, .9f, .5f) : new Color(.9f, .25f, .2f);
            GUI.DrawTexture(new Rect(back.x + 1, back.y + 1, 42f * current / max, 4), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
