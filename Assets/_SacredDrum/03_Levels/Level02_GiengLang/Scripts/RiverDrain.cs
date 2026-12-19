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
        // Each entry is the left and right bank at a row boundary, north to south.
        [SerializeField] private Vector2[] banks;
        private int firstRow;
        private int rowCount;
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
            if (rows.Count > 0)
            {
                firstRow = rows[0].y;
                rowCount = firstRow - rows[^1].y + 1;
            }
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
            var cell = water.WorldToCell(position);
            if (!water.HasTile(cell) || water.GetColor(cell).a <= .35f) return false;
            var edges = BanksAt(position.y);
            return position.x >= edges.x && position.x <= edges.y;
        }

        private Vector2 BanksAt(float worldY)
        {
            float row = Mathf.Clamp(firstRow + 1 - worldY, 0, banks.Length - 1);
            int index = Mathf.FloorToInt(row);
            return Vector2.Lerp(banks[index], banks[Mathf.Min(index + 1, banks.Length - 1)], row - index);
        }

        internal float CenterAt(float worldY)
        {
            var edges = BanksAt(worldY);
            return (edges.x + edges.y) * .5f;
        }

        private IEnumerator Drain()
        {
            riverbed.gameObject.SetActive(true);
            while (progress < destination)
            {
                yield return null;
                progress = Mathf.MoveTowards(progress, destination, Time.deltaTime / duration);
                float head = progress * (rowCount + 2);
                foreach (var cell in rows)
                {
                    float exposed = Mathf.Clamp01((head - (firstRow - cell.y)) / 3f);
                    water.SetColor(cell, new Color(1f, 1f, 1f, 1f - exposed));
                }
                if (retreatFoam)
                {
                    float y = firstRow + 1 - head;
                    retreatFoam.transform.position = new Vector3(CenterAt(y), y, 0);
                    retreatFoam.enabled = water.HasTile(water.WorldToCell(retreatFoam.transform.position));
                }
                if (riverAudio) riverAudio.volume = initialVolume * (1f - progress * .8f);
            }
            if (retreatFoam) retreatFoam.enabled = false;
            routine = null;
            if (progress < 1f) yield break;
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
    }
}
