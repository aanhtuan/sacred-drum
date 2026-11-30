using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    public sealed class ThrowingStone : MonoBehaviour
    {
        public static event Action<Vector3> NoiseCreated;
        [SerializeField, Min(0)] private int stones = 3;
        [SerializeField, Min(.5f)] private float throwDistance = 4f;

        public int StonesLeft => stones;

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) TryThrow();
        }

        public bool TryThrow()
        {
            if (stones <= 0 || !Level1Manager.CanPlay) return false;
            PlayerController player = GetComponent<PlayerController>();
            if (player == null || !player.CanControl) return false;
            Vector3 target = transform.position + (Vector3)player.LastFacingDirection * throwDistance;
            stones--;
            NoiseCreated?.Invoke(target);
            return true;
        }
    }
}
