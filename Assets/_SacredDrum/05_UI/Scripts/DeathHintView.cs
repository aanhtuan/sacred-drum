using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class DeathHintView : MonoBehaviour
    {
        private PlayerController player;
        private readonly List<Vector2> path = new List<Vector2>(128);
        private readonly SpriteRenderer[] fireflies = new SpriteRenderer[4];
        private float nextPathTime;
        private Vector2 restPoint;
        public bool IsShowing { get; private set; }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            for (int i = 0; i < fireflies.Length; i++)
            {
                var glow = new GameObject("HintFirefly");
                glow.transform.SetParent(transform);
                glow.transform.localScale = new Vector3(.07f, .1f, 1);
                fireflies[i] = glow.AddComponent<SpriteRenderer>();
                fireflies[i].sprite = HitEffect.Pixel;
                fireflies[i].sharedMaterial = HitEffect.Material;
                fireflies[i].color = new Color(.75f, 1f, .35f, .8f);
                fireflies[i].sortingOrder = 155;
            }
        }

        private void Update()
        {
            IsShowing = player != null && Level1Manager.CanPlay && DeathHints.IsNearHint(player.transform.position);
            foreach (var fly in fireflies) fly.enabled = IsShowing;
            if (!IsShowing) return;
            if (Time.time >= nextPathTime)
            {
                restPoint = FindRestPoint();
                nextPathTime = Time.time + 1f;
            }
            for (int i = 0; i < fireflies.Length; i++)
            {
                float angle = Time.time * 1.5f + i * 1.6f;
                fireflies[i].transform.position = restPoint + new Vector2(Mathf.Cos(angle) * .3f, Mathf.Sin(angle * 1.3f) * .2f);
            }
        }

        private Vector2 FindRestPoint()
        {
            Lamp nearest = null;
            float distance = float.MaxValue;
            foreach (var lamp in FindObjectsByType<Lamp>())
            {
                float current = Vector2.SqrMagnitude(lamp.transform.position - player.transform.position);
                if (current >= distance) continue;
                nearest = lamp;
                distance = current;
            }
            if (nearest == null || MapNavigation.Instance == null) return player.transform.position;
            MapNavigation.Instance.FindPath(player.transform.position, nearest.transform.position, path);
            return path.Count > 0 ? path[Mathf.Min(2, path.Count - 1)] : nearest.transform.position;
        }
    }
}
