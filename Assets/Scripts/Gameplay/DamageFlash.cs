using System.Collections;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class DamageFlash : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private Color normalColor;
        internal Color NormalColor => normalColor;
        private Coroutine flashing;
        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (sprite != null) normalColor = sprite.color;
        }
        public void ResetVisual()
        {
            StopAllCoroutines();
            flashing = null;
            if (sprite) sprite.color = normalColor;
        }
        public void Flash(float seconds = .2f)
        {
            if (sprite == null) return;
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Blink(seconds));
        }
        public void FadeOut(float seconds)
        {
            if (sprite == null) return;
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Fade(seconds));
        }
        private IEnumerator Fade(float seconds)
        {
            float started = Time.time;
            while (Time.time < started + seconds)
            {
                sprite.color = Color.Lerp(new Color(1f, .3f, .3f), new Color(.4f, .4f, .4f, .2f), (Time.time - started) / seconds);
                yield return null;
            }
            flashing = null;
        }
        private IEnumerator Blink(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                sprite.color = new Color(1, .35f, .35f, .4f);
                yield return new WaitForSeconds(.07f);
                sprite.color = normalColor;
                yield return new WaitForSeconds(.07f);
            }
            sprite.color = normalColor;
            flashing = null;
        }
        private void OnDisable()
        {
            if (sprite != null) sprite.color = normalColor;
        }
    }
}
