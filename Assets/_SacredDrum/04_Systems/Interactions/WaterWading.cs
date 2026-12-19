using UnityEngine;
using UnityEngine.Tilemaps;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class WaterWading : MonoBehaviour
    {
        private Tilemap water;
        private PlayerController movement;
        private Rigidbody2D body;
        private float nextRipple;
        public bool InWater { get; private set; }
        private void Start()
        {
            movement = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            foreach (var map in FindObjectsByType<Tilemap>())
                if (map.transform.parent.name == "Water") water = map;
        }
        private void Update()
        {
            InWater = water != null && water.HasTile(water.WorldToCell(transform.position));
            movement.WaterSpeed = InWater ? .55f : 1;
            if (!InWater || body.linearVelocity.sqrMagnitude < .01f || Time.time < nextRipple) return;
            nextRipple = Time.time + .23f;
            WaterRipple.Create(transform.position + Vector3.up * .08f);
        }
        private void OnDisable() { if (movement != null) movement.WaterSpeed = 1; }
    }
}
