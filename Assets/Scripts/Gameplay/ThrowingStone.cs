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
        [SerializeField] private GiengLangAdventure well;
        [SerializeField] private WaterTrapPlate[] targets;
        [SerializeField] private SpriteRenderer flyingStone;

        public int StonesLeft => stones;
        private const float FlightTime = .24f;
        private float launchedAt;
        private float readyAt;
        private Vector3 origin;
        private Vector3 destination;
        private WaterTrapPlate plate;

        private void Update()
        {
            if (flyingStone && flyingStone.enabled) UpdateFlight();
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) TryThrow();
        }

        public bool TryThrow()
        {
            if ((!well && stones <= 0) || !Level1Manager.CanPlay) return false;
            PlayerController player = GetComponent<PlayerController>();
            if (player == null || !player.CanControl || player.IsStunned) return false;
            Vector3 target = transform.position + (Vector3)player.LastFacingDirection * throwDistance;
            if (well)
            {
                if (!well.IsExploring || Time.time < readyAt) return false;
                plate = FindPlate(player.LastFacingDirection);
                origin = transform.position + Vector3.up * .45f;
                destination = plate ? plate.transform.position : target;
                launchedAt = Time.time;
                readyAt = launchedAt + .8f;
                flyingStone.transform.position = origin;
                flyingStone.enabled = true;
                return true;
            }
            stones--;
            NoiseCreated?.Invoke(target);
            return true;
        }

        private WaterTrapPlate FindPlate(Vector2 facing)
        {
            WaterTrapPlate nearest = null;
            float range = throwDistance + .4f;
            foreach (var candidate in targets)
            {
                if (!candidate || !candidate.isActiveAndEnabled) continue;
                Vector2 delta = candidate.transform.position - transform.position;
                float distance = delta.magnitude;
                if (distance > range || Vector2.Dot(delta.normalized, facing) < .72f ||
                    !CombatSight.IsClear(transform.position, candidate.transform.position, gameObject, candidate.gameObject))
                    continue;
                range = distance;
                nearest = candidate;
            }
            return nearest;
        }

        private void UpdateFlight()
        {
            if (!well.IsExploring)
            {
                flyingStone.enabled = false;
                return;
            }
            float travel = Mathf.Clamp01((Time.time - launchedAt) / FlightTime);
            flyingStone.transform.position = Vector3.Lerp(origin, destination, travel) +
                Vector3.up * (Mathf.Sin(Mathf.PI * travel) * .65f);
            flyingStone.transform.rotation = Quaternion.Euler(0f, 0f, travel * 260f);
            if (travel < 1f) return;
            flyingStone.enabled = false;
            if (plate) plate.Strike();
            NoiseCreated?.Invoke(destination);
        }
    }
}
