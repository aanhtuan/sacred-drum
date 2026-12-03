using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class FragmentPresentation : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer halo;

        private Vector3 idlePosition;

        private void Awake() => idlePosition = visual.transform.localPosition;

        private void LateUpdate()
        {
            float pulse = Mathf.Sin(Time.time * 3f);
            visual.transform.localPosition = idlePosition + Vector3.up * (pulse * .10f);
            halo.color = new Color(1f, .78f, .33f, .58f + pulse * .16f);
        }
    }
}
