using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class WaterRipple : MonoBehaviour
    {
        private float age;
        private LineRenderer line;
        public static void Create(Vector3 position)
        {
            var go = new GameObject("WadingRipple");
            go.transform.position = position;
            var ripple = go.AddComponent<WaterRipple>();
            ripple.line = go.AddComponent<LineRenderer>();
            var line = ripple.line;
            line.sharedMaterial = HitEffect.Material;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 24;
            line.startWidth = line.endWidth = .025f;
            line.sortingOrder = 100;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2 / 24;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * .35f, Mathf.Sin(a) * .15f, 0));
            }
        }
        private void Update()
        {
            age += Time.deltaTime;
            transform.localScale = Vector3.one * (1 + age * 2);
            line.startColor = line.endColor = new Color(.6f, .85f, 1, 1 - age / .6f);
            if (age >= .6f) Destroy(gameObject);
        }
    }
}
