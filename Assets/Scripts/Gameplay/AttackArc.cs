using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class AttackArc : MonoBehaviour
    {
        private float age;
        private LineRenderer[] lines;
        public static void Create(Vector3 origin, Vector2 direction, bool claw, float reach = .65f, float halfAngle = 57f)
        {
            var go = new GameObject(claw ? "ClawSlash" : "StaffSwing");
            go.transform.position = origin;
            var arc = go.AddComponent<AttackArc>();
            arc.lines = new LineRenderer[claw ? 3 : 1];
            float angle = Mathf.Atan2(direction.y, direction.x);
            for (int n = 0; n < arc.lines.Length; n++)
            {
                var line = new GameObject("Trail").AddComponent<LineRenderer>();
                line.transform.SetParent(go.transform, false);
                line.useWorldSpace = false;
                line.sharedMaterial = HitEffect.Material;
                line.sortingOrder = 160;
                line.startWidth = claw ? .05f : .09f;
                line.endWidth = .01f;
                line.startColor = line.endColor = claw ? new Color(1, .35f, .25f) : new Color(1, .88f, .5f);
                line.positionCount = 12;
                for (int i = 0; i < 12; i++)
                {
                    float a = angle + Mathf.Lerp(-halfAngle, halfAngle, i / 11f) * Mathf.Deg2Rad;
                    float radius = halfAngle == 0 ? reach * i / 11f : reach + n * .13f;
                    line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius);
                }
                arc.lines[n] = line;
            }
        }
        private void Update()
        {
            age += Time.deltaTime;
            foreach (var line in lines)
            {
                Color color = line.startColor;
                color.a = Mathf.Clamp01(1 - age / .22f);
                line.startColor = line.endColor = color;
            }
            if (age > .22f) Destroy(gameObject);
        }
    }
}
