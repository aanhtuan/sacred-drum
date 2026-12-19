using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Unity.Profiling;

namespace SacredDrum.Gameplay
{
    public sealed class MapNavigation : MonoBehaviour
    {
        public static MapNavigation Instance { get; private set; }
        public Tilemap Walls { get; private set; }
        public int Version { get; private set; }
        private static readonly ProfilerMarker pathMarker = new ProfilerMarker("SacredDrum.FindPath");
        private static readonly Vector3Int[] steps = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        private BoundsInt bounds;
        private bool[] solid;
        private int[] visited;
        private int[] parent;
        private int[] queue;
        private int search;
        private DragonFire[] fires;
        private TimedShortcut shortcut;
        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }
        public static bool IsSolid(Tilemap map, Vector3Int cell) => map.GetColliderType(cell) != Tile.ColliderType.None;

        public void SetWalls(Tilemap walls)
        {
            Walls = walls;
            bounds = walls.cellBounds;
            int count = bounds.size.x * bounds.size.y;
            solid = new bool[count];
            visited = new int[count];
            parent = new int[count];
            queue = new int[count];
            search = 0;
            foreach (var cell in bounds.allPositionsWithin) solid[Index(cell)] = IsSolid(walls, cell);
            fires = FindObjectsByType<DragonFire>();
            shortcut = FindAnyObjectByType<TimedShortcut>();
            Version++;
        }
        public void RefreshHazards() => Version++;
        private int Index(Vector3Int cell) => (cell.y - bounds.yMin) * bounds.size.x + cell.x - bounds.xMin;
        private Vector3Int Cell(int index) => new Vector3Int(index % bounds.size.x + bounds.xMin, index / bounds.size.x + bounds.yMin, 0);
        private bool IsRestricted(Vector3Int cell, bool avoidSafeZones)
        {
            Vector2 point = Walls.GetCellCenterWorld(cell);
            if (shortcut && shortcut.Blocks(point)) return true;
            if (avoidSafeZones && SafeZone.Contains(point)) return true;
            foreach (var fire in fires)
                if (fire != null && fire.isActiveAndEnabled && fire.Covers(point)) return true;
            return false;
        }

        // The caller owns/reuses the path. BFS buffers are reused too: no allocations per search.
        public void FindPath(Vector2 from, Vector2 target, List<Vector2> path, bool avoidSafeZones = false)
        {
            using (pathMarker.Auto())
            {
                path.Clear();
                if (Walls == null || !bounds.Contains(Walls.WorldToCell(from))) { path.Add(target); return; }
                Vector3Int start = Walls.WorldToCell(from);
                Vector3Int goal = Walls.WorldToCell(target);
                int first = Index(start);
                int closest = first;
                int head = 0, tail = 0;
                if (++search == int.MaxValue) { System.Array.Clear(visited, 0, visited.Length); search = 1; }
                queue[tail++] = first;
                visited[first] = search;
                parent[first] = first;
                while (head < tail)
                {
                    int current = queue[head++];
                    Vector3Int cell = Cell(current);
                    if ((cell - goal).sqrMagnitude < (Cell(closest) - goal).sqrMagnitude) closest = current;
                    if (cell == goal) { closest = current; break; }
                    foreach (var step in steps)
                    {
                        Vector3Int next = cell + step;
                        if (!bounds.Contains(next)) continue;
                        int index = Index(next);
                        if (visited[index] == search || solid[index] || IsRestricted(next, avoidSafeZones)) continue;
                        visited[index] = search;
                        parent[index] = current;
                        queue[tail++] = index;
                    }
                }
                bool reached = Cell(closest) == goal;
                for (int cell = closest; cell != first; cell = parent[cell]) path.Add(Walls.GetCellCenterWorld(Cell(cell)));
                path.Reverse();
                if (reached && !IsRestricted(goal, avoidSafeZones))
                {
                    if (path.Count > 0) path[path.Count - 1] = target;
                    else path.Add(target);
                }
            }
        }
    }
}
