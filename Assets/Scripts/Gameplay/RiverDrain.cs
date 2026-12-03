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

        private bool started;

        internal void Begin(Action onComplete)
        {
            if (started) return;
            started = true;
            StartCoroutine(Drain(onComplete));
        }

        private IEnumerator Drain(Action onComplete)
        {
            var rows = new List<Vector3Int>();
            foreach (var cell in water.cellBounds.allPositionsWithin)
            {
                if (!water.HasTile(cell)) continue;
                rows.Add(cell);
                water.SetTileFlags(cell, water.GetTileFlags(cell) & ~TileFlags.LockColor);
            }
            if (rows.Count == 0)
            {
                onComplete?.Invoke();
                yield break;
            }
            rows.Sort((left, right) => right.y.CompareTo(left.y));
            var bridgeRows = FindBridgeRows(rows[0].x);
            riverbed.gameObject.SetActive(true);
            SetBankOpacity(rows, 0, rows.Count, 0);
            SetBridgeOpacity(bridgeRows, float.PositiveInfinity);
            float initialVolume = riverAudio ? riverAudio.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float progress = Mathf.Clamp01(elapsed / duration);
                float head = progress * rows.Count;
                for (int i = 0; i < rows.Count; i++)
                {
                    float exposed = Mathf.Clamp01((head - i) / 3f);
                    float opacity = 1f - exposed;
                    water.SetColor(rows[i], new Color(1f, 1f, 1f, opacity));
                    SetBankOpacity(rows, i, i + 1, exposed);
                }
                SetBridgeOpacity(bridgeRows, GetFrontY(rows, head));
                UpdateFoam(rows, head, progress);
                if (riverAudio) riverAudio.volume = initialVolume * (1f - progress);
                yield return null;
                elapsed += Time.deltaTime;
            }
            SetBankOpacity(rows, 0, rows.Count, 1f);
            SetBridgeOpacity(bridgeRows, float.NegativeInfinity);
            if (retreatFoam) retreatFoam.enabled = false;
            if (riverAudio) riverAudio.Stop();
            onComplete?.Invoke();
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
