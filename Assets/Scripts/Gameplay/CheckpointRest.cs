using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Each checkpoint owns its recharge. Saving never consumes or grants a life.
    internal sealed class CheckpointRest
    {
        internal const float RespawnProtection = 2f;
        private const float Recharge = 30f;
        private float readyAt;
        internal int SecondsLeft => Mathf.CeilToInt(Mathf.Max(0, readyAt - Time.time));

        internal void Restore(float seconds) => readyAt = Time.time + Mathf.Clamp(seconds, 0, Recharge);

        internal string Heal(PlayerController player)
        {
            if (SecondsLeft > 0) return $"Hồi máu sau {SecondsLeft}s.";
            var inventory = player.GetComponent<FieldInventory>();
            if (!inventory || !inventory.HealPlayer(inventory.PlayerMaxHealth)) return "Máu đã đầy.";
            readyAt = Time.time + Recharge;
            return "Đã hồi đầy máu.";
        }
    }
}
