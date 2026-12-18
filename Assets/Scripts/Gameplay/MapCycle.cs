using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SacredDrum.Gameplay
{
    public sealed class MapCycle : MonoBehaviour
    {
        [Serializable]
        public class Layout
        {
            public GameObject[] layers;
            public GameObject details;
            public Tilemap walls;
            public Tilemap collision;
        }
        [Serializable]
        public class EnemyRoute
        {
            public ScarecrowPatrol enemy;
            public Vector2[] routeA;
            public Vector2[] routeB;
        }
        public Layout[] layouts;
        public EnemyRoute[] enemyRoutes;
        public float period = 90;
        public float warningSeconds = 5;
        public int CurrentLayout { get; private set; }
        public int ChangeCount { get; private set; }
        public bool IsChanging { get; private set; }
        public bool WaitingForPlayer { get; private set; }
        public float Remaining => Mathf.Max(0, nextChange - Time.time);
        public bool IsWarning => !IsChanging && Remaining <= warningSeconds;
        private float nextChange;
        private PlayerController player;
        private MapNavigation navigation;
        private MapShiftView view;
        private AshRatKeykeeper keeper;
        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            navigation = GetComponent<MapNavigation>();
            view = GetComponent<MapShiftView>();
            keeper = FindAnyObjectByType<AshRatKeykeeper>(FindObjectsInactive.Include);
            if (keeper) FieldPopulation.Populate(this);
            Apply(0);
            RestartTimer();
        }
        [ContextMenu("Restart map timer")]
        public void RestartTimer() => nextChange = Time.time + period;

        private void Update()
        {
            if (IsChanging || layouts == null || layouts.Length != 2) return;
            if (!IsWarning) return;
            var next = layouts[1 - CurrentLayout];
            view.ShowWarning(layouts[CurrentLayout].collision, next.collision);
            foreach (var route in enemyRoutes)
                if (route.enemy != null && ClosingOn(route.enemy.GetComponent<Collider2D>(), next.collision))
                    route.enemy.MoveToSafety(FindSharedSafePoint(route.enemy.transform.position, next.collision));
            if (keeper && keeper.OnPatrol && keeper.gameObject.activeInHierarchy && ClosingOn(keeper.GetComponent<Collider2D>(), next.collision))
            {
                keeper.ClearPassage(FindSharedSafePoint(keeper.transform.position, next.collision));
                return;
            }
            if (Remaining > 0) return;
            WaitingForPlayer = player != null && ClosingOn(player.GetComponent<Collider2D>(), next.collision);
            if (WaitingForPlayer) return;
            foreach (var route in enemyRoutes)
                if (route.enemy != null && ClosingOn(route.enemy.GetComponent<Collider2D>(), next.collision)) return;
            StartCoroutine(Change());
        }
        private bool ClosingOn(Collider2D body, Tilemap future)
        {
            if (body == null || !body.enabled) return false;
            Vector3Int min = future.WorldToCell(body.bounds.min);
            Vector3Int max = future.WorldToCell(body.bounds.max);
            for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                    if (MapNavigation.IsSolid(future, new Vector3Int(x, y, 0))) return true;
            return false;
        }
        internal Vector2 KeyDropPoint(Vector2 position)
        {
            var next = layouts[1 - CurrentLayout].collision;
            return MapNavigation.IsSolid(next, next.WorldToCell(position))
                ? FindSharedSafePoint(position, next, requireLineOfSight: false) : position;
        }

        private Vector2 FindSharedSafePoint(Vector2 from, Tilemap future, bool requireLineOfSight = true)
        {
            var current = layouts[CurrentLayout].collision;
            Vector3Int center = current.WorldToCell(from);
            for (int radius = 1; radius < 8; radius++)
                for (int y = -radius; y <= radius; y++)
                    for (int x = -radius; x <= radius; x++)
                    {
                        Vector3Int cell = center + new Vector3Int(x, y, 0);
                        if (!current.cellBounds.Contains(cell) || MapNavigation.IsSolid(current, cell) || MapNavigation.IsSolid(future, cell)) continue;
                        Vector2 point = current.GetCellCenterWorld(cell);
                        if (!requireLineOfSight || CombatSight.IsClear(from, point, gameObject, gameObject)) return point;
                    }
            return from;
        }
        private IEnumerator Change()
        {
            IsChanging = true;
            WaitingForPlayer = false;
            int next = 1 - CurrentLayout;
            if (player != null) player.StopFor(.7f);
            foreach (var route in enemyRoutes) if (route.enemy != null) route.enemy.PauseFor(.7f);
            layouts[CurrentLayout].details.SetActive(false);
            view.Begin(layouts[CurrentLayout], layouts[next]);
            float started = Time.time;
            while (Time.time < started + .6f)
            {
                view.Draw((Time.time - started) / .6f);
                yield return null;
            }
            view.Finish();
            Apply(next);
            view.ClearWarning();
            ChangeCount++;
            RestartTimer();
            IsChanging = false;
        }
        private void Apply(int index)
        {
            CurrentLayout = index;
            for (int i = 0; i < layouts.Length; i++)
            {
                foreach (var layer in layouts[i].layers)
                {
                    // Keep Grid active so WorldToCell also works for the next layout.
                    layer.SetActive(true);
                    foreach (var renderer in layer.GetComponentsInChildren<Renderer>()) renderer.enabled = i == index;
                    foreach (var shape in layer.GetComponentsInChildren<Collider2D>()) shape.enabled = i == index;
                }
                layouts[i].details.SetActive(i == index);
            }
            navigation.SetWalls(layouts[index].collision);
            foreach (var route in enemyRoutes)
                if (route.enemy != null) route.enemy.SetRoute(index == 0 ? route.routeA : route.routeB);
            Physics2D.SyncTransforms();
            var collider = layouts[index].collision.GetComponent<TilemapCollider2D>();
            if (collider != null && collider.hasTilemapChanges) collider.ProcessTilemapChanges();
        }
    }
}
