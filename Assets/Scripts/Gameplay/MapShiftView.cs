using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

namespace SacredDrum.Gameplay
{
    public sealed class MapShiftView : MonoBehaviour
    {
        private GameObject warningRoot;
        private readonly List<Tilemap> oldGhosts = new List<Tilemap>();
        private readonly List<Tilemap> newGhosts = new List<Tilemap>();
        private readonly List<TilemapRenderer> hidden = new List<TilemapRenderer>();
        public void ShowWarning(Tilemap current, Tilemap future)
        {
            if (warningRoot != null) return;
            warningRoot = new GameObject("ClosingCellWarning");
            foreach (var cell in future.cellBounds.allPositionsWithin)
            {
                if (!MapNavigation.IsSolid(future, cell) || MapNavigation.IsSolid(current, cell)) continue;
                var go = new GameObject("ClosingCell");
                go.transform.SetParent(warningRoot.transform);
                go.transform.position = future.GetCellCenterWorld(cell);
                go.transform.localScale = Vector3.one * .95f;
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = HitEffect.Pixel;
                sprite.sharedMaterial = HitEffect.Material;
                sprite.color = new Color(1, .25f, .05f, .3f);
                sprite.sortingOrder = 85;
            }
        }
        public void ClearWarning()
        {
            if (warningRoot != null) Destroy(warningRoot);
        }
        public void Begin(MapCycle.Layout oldLayout, MapCycle.Layout newLayout)
        {
            AddGhosts(oldLayout, oldGhosts);
            AddGhosts(newLayout, newGhosts);
            Draw(0);
        }
        private void AddGhosts(MapCycle.Layout layout, List<Tilemap> ghosts)
        {
            foreach (var layer in layout.layers)
                foreach (var map in layer.GetComponentsInChildren<Tilemap>())
                {
                    if (map == layout.collision) continue;
                    ghosts.Add(MakeGhost(map, "Moving_" + layer.name));
                    var renderer = map.GetComponent<TilemapRenderer>();
                    hidden.Add(renderer);
                    renderer.enabled = false;
                }
        }
        private Tilemap MakeGhost(Tilemap source, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(source.layoutGrid.transform, false);
            go.transform.position = source.transform.position;
            var map = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            var original = source.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder + 1;
            map.SetTilesBlock(source.cellBounds, source.GetTilesBlock(source.cellBounds));
            return map;
        }
        public void Draw(float progress)
        {
            // Roads and walls crossfade together; the permanent floor and safe room stay still.
            float eased = Mathf.SmoothStep(0, 1, progress);
            foreach (var map in oldGhosts) map.color = new Color(1, 1, 1, 1 - eased);
            foreach (var map in newGhosts) map.color = new Color(1, 1, 1, eased);
        }
        public void Finish()
        {
            foreach (var renderer in hidden) renderer.enabled = false;
            foreach (var map in oldGhosts) Destroy(map.gameObject);
            foreach (var map in newGhosts) Destroy(map.gameObject);
            hidden.Clear();
            oldGhosts.Clear();
            newGhosts.Clear();
        }
    }
}
