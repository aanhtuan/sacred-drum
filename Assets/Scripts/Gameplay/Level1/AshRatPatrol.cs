using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed partial class AshRatKeykeeper
    {
        private const float DenRest = 120f;
        private static readonly Vector2[] Circuit =
        {
            new(20.5f,-5.5f), new(34.5f,-5.5f), new(30.5f,-14.5f),
            new(10.5f,-15.5f), new(12.5f,-23.5f), new(35.5f,-23.5f),
            new(33.5f,-31.5f), new(9.5f,-30.5f)
        };
        private readonly List<Vector2> trail = new(128);
        private PlayerStealth stealth;
        private CircleCollider2D shell;
        private MapCycle cycle;
        private Vector2 denOffset, lastSeen, goal, previous, escape;
        private float denRadius, departAt, searchUntil, repathAt, stuckTime;
        private int stop, step, version = -1;
        private bool relocating;
        public bool OnPatrol { get; private set; }
        public bool Pursuing => Engaged || Time.time < searchUntil;
        internal void ClearPassage(Vector2 point)
        {
            if (!OnPatrol || health.IsDead) return;
            if (!relocating) version = -1;
            escape = point;
            relocating = true;
            activeAttack = false;
            telegraph.enabled = false;
        }

        private void PrepareCircuit()
        {
            cycle = FindAnyObjectByType<MapCycle>();
            stealth = player ? player.GetComponent<PlayerStealth>() : null;
            shell = GetComponent<CircleCollider2D>();
            denOffset = shell.offset;
            denRadius = shell.radius;
            departAt = Time.time + DenRest;
        }

        private void RestInDen()
        {
            OnPatrol = relocating = false;
            shell.radius = denRadius;
            shell.offset = denOffset;
            departAt = Time.time + DenRest;
            searchUntil = stuckTime = 0;
            version = -1;
            body.linearVelocity = Vector2.zero;
        }

        private void StartCircuit()
        {
            OnPatrol = true;
            stop = 0;
            previous = body.position;
            // Place the navigation footprint at the feet for one-cell passages.
            shell.offset = Vector2.zero;
            shell.radius = .42f / Mathf.Abs(transform.lossyScale.x);
            foreach (var enemy in FindObjectsByType<EnemyHealth>())
                if (enemy != health && enemy.TryGetComponent<Collider2D>(out var other))
                    Physics2D.IgnoreCollision(shell, other);
            Level1Manager.Instance?.ShowMessage("Chuột Tro đã rời hang! Núp trong bụi hoặc chạy về đèn để cắt đuôi.");
        }

        private void TrackPlayer(Vector2 target, Vector2 delta)
        {
            bool seen = !relocating && !SafeZone.Contains(target) && (!stealth || !stealth.IsHidden)
                && delta.sqrMagnitude < 6.5f * 6.5f
                && (OnPatrol || (target - home).sqrMagnitude < 49f)
                && CombatSight.IsClear(body.position, target, gameObject, player.gameObject);
            if (seen)
            {
                if (OnPatrol && !Pursuing)
                    Level1Manager.Instance?.ShowMessage("Chuột Tro đã phát hiện bạn! Cắt tầm nhìn để thoát.", 2f);
                lastSeen = target;
                searchUntil = Time.time + 3f;
            }
            Engaged = seen;
            if (!OnPatrol && !Pursuing && !activeAttack && cycle && Time.time >= departAt)
                StartCircuit();
        }

        private void FollowCircuit()
        {
            var nav = MapNavigation.Instance;
            if (!nav || cycle.IsChanging) { body.linearVelocity = Vector2.zero; return; }
            Vector2 destination = relocating ? escape : Pursuing ? lastSeen :
                stop < Circuit.Length ? Circuit[stop] : home;
            if ((destination - body.position).sqrMagnitude < (relocating ? .0064f : .16f))
            {
                body.linearVelocity = Vector2.zero;
                if (relocating) relocating = false;
                else if (!Pursuing)
                {
                    if (stop == Circuit.Length) RestInDen();
                    else stop++;
                }
                return;
            }
            bool stalled = (body.position - previous).sqrMagnitude < .000004f;
            previous = body.position;
            stuckTime = stalled ? stuckTime + Time.fixedDeltaTime : 0;
            if (stuckTime > 4f && !Pursuing && !relocating && stop < Circuit.Length)
            {
                stop++;
                stuckTime = 0;
            }
            if (nav.Version != version || (Time.time >= repathAt &&
                (step >= trail.Count || (destination - goal).sqrMagnitude > .25f || stuckTime > .4f)))
            {
                goal = destination;
                nav.FindPath(body.position, goal, trail, true);
                version = nav.Version;
                repathAt = Time.time + .25f;
                step = 0;
            }
            while (step < trail.Count && (trail[step] - body.position).sqrMagnitude < .008f) step++;
            Vector2 dir = step < trail.Count ? trail[step] - body.position : Vector2.zero;
            if (Mathf.Abs(dir.x) > .06f) sprite.flipX = dir.x > 0;
            body.linearVelocity = Vector2.ClampMagnitude(dir / Time.fixedDeltaTime, Pursuing ? 3.65f : 2.55f);
        }
    }
}
