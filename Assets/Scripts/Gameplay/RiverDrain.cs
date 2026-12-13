using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class RiverDrain : MonoBehaviour
    {
        [SerializeField] private Tilemap water;
        [SerializeField] private Tilemap riverbed;
        [SerializeField] private SpriteRenderer retreatFoam;
        [SerializeField] private AudioSource riverAudio;
        [SerializeField, Min(.25f)] private float duration = 2.8f;

        private readonly List<Vector3Int> rows = new();
        private List<Vector3Int> bridgeRows;
        private float progress;
        private float destination;
        private float initialVolume;
        private Action completed;
        private Coroutine routine;
        internal bool IsMoving => routine != null;
        internal int RecededSections => Mathf.Min(3, Mathf.FloorToInt(progress * 3f + .001f));

        private void Awake()
        {
            foreach (var cell in water.cellBounds.allPositionsWithin)
                if (water.HasTile(cell)) rows.Add(cell);
            rows.Sort((left, right) => right.y.CompareTo(left.y));
            bridgeRows = rows.Count == 0 ? new List<Vector3Int>() : FindBridgeRows(rows[0].x);
            initialVolume = riverAudio ? riverAudio.volume : 0f;
        }

        internal void RecedeTo(int sections, Action onComplete = null)
        {
            if (rows.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }
            completed += onComplete;
            destination = Mathf.Max(destination, Mathf.Clamp01(sections / 3f));
            if (destination <= progress)
            {
                InvokeCompletion();
                return;
            }
            if (routine == null) routine = StartCoroutine(Drain());
        }

        internal bool IsWetAt(Vector2 position)
        {
            if (rows.Count == 0 || progress >= 1f) return false;
            var row = water.WorldToCell(position);
            row.x = rows[0].x;
            return water.HasTile(row) && water.GetColor(row).a > .35f;
        }

        private IEnumerator Drain()
        {
            if (!riverbed.gameObject.activeSelf)
            {
                foreach (var cell in rows)
                    water.SetTileFlags(cell, water.GetTileFlags(cell) & ~TileFlags.LockColor);
                riverbed.gameObject.SetActive(true);
                SetBankOpacity(rows, 0, rows.Count, 0);
                SetBridgeOpacity(bridgeRows, float.PositiveInfinity);
            }

            while (progress < destination)
            {
                yield return null;
                progress = Mathf.MoveTowards(progress, destination, Time.deltaTime / duration);
                float head = progress * (rows.Count + 2);
                for (int i = 0; i < rows.Count; i++)
                {
                    float exposed = Mathf.Clamp01((head - i) / 3f);
                    float opacity = 1f - exposed;
                    water.SetColor(rows[i], new Color(1f, 1f, 1f, opacity));
                    SetBankOpacity(rows, i, i + 1, exposed);
                }
                SetBridgeOpacity(bridgeRows, GetFrontY(rows, head));
                UpdateFoam(rows, head, Mathf.InverseLerp(0f, rows.Count, head));
                if (riverAudio) riverAudio.volume = initialVolume * (1f - progress * .8f);
            }
            if (retreatFoam) retreatFoam.enabled = false;
            routine = null;
            if (progress < 1f) yield break;
            SetBridgeOpacity(bridgeRows, float.NegativeInfinity);
            if (riverAudio) riverAudio.Stop();
            InvokeCompletion();
        }

        private void InvokeCompletion()
        {
            if (progress < 1f) return;
            var callback = completed;
            completed = null;
            callback?.Invoke();
        }

        private List<Vector3Int> FindBridgeRows(int channelX)
        {
            var bridges = new List<Vector3Int>();
            foreach (var cell in riverbed.cellBounds.allPositionsWithin)
            {
                if (cell.x == channelX && riverbed.HasTile(cell) && !water.HasTile(cell)) bridges.Add(cell);
            }
            return bridges;
        }

        private void SetBridgeOpacity(List<Vector3Int> bridgeRows, float headY)
        {
            foreach (var cell in bridgeRows)
            {
                float alpha = Mathf.Clamp01((cell.y - headY + .35f) / .85f);
                var tint = new Color(1f, 1f, 1f, alpha);
                riverbed.SetColor(cell + Vector3Int.left, tint);
                riverbed.SetColor(cell, tint);
                riverbed.SetColor(cell + Vector3Int.right, tint);
            }
        }

        private static float GetFrontY(List<Vector3Int> rows, float head)
        {
            int index = Mathf.Clamp(Mathf.FloorToInt(head), 0, rows.Count - 1);
            int next = Mathf.Min(index + 1, rows.Count - 1);
            return Mathf.Lerp(rows[index].y, rows[next].y, head - index);
        }

        private void SetBankOpacity(List<Vector3Int> rows, int start, int end, float alpha)
        {
            var tint = new Color(1f, 1f, 1f, alpha);
            for (int i = start; i < end; i++)
            {
                var cell = rows[i];
                riverbed.SetColor(cell + Vector3Int.left, tint);
                riverbed.SetColor(cell + Vector3Int.right, tint);
            }
        }

        private void UpdateFoam(List<Vector3Int> rows, float head, float progress)
        {
            if (!retreatFoam) return;
            int index = Mathf.Clamp(Mathf.FloorToInt(head), 0, rows.Count - 1);
            int next = Mathf.Min(index + 1, rows.Count - 1);
            bool waterIsContinuous = rows[index].y - rows[next].y <= 1;
            retreatFoam.enabled = waterIsContinuous && progress > .018f && progress < .97f;
            retreatFoam.transform.position = Vector3.Lerp(water.GetCellCenterWorld(rows[index]),
                water.GetCellCenterWorld(rows[next]), head - index);
        }
    }
}
