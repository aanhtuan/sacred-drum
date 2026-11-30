using UnityEngine;

namespace SacredDrum.Gameplay
{
    // Small sprite fragments use the same unlit material as the other 2D effects.
    public sealed class HitEffect : MonoBehaviour
    {
        private Vector3 velocity;
        private float remaining = .4f;
        private SpriteRenderer sprite;
        private static Sprite pixel;
        private static Material material;

        public static Sprite Pixel
        {
            get
            {
                if (pixel == null)
                    pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
                return pixel;
            }
        }
        public static Material Material
        {
            get
            {
                if (material == null) material = new Material(Shader.Find("Sprites/Default"));
                return material;
            }
        }
        public static void Create(Vector3 position, Color color, bool straw)
        {
            for (int i = 0; i < (straw ? 10 : 6); i++)
            {
                var piece = new GameObject(straw ? "Straw" : "HitSpark");
                piece.transform.position = position;
                piece.transform.localScale = straw ? new Vector3(.055f, .18f, 1) : Vector3.one * .07f;
                piece.transform.rotation = Quaternion.Euler(0, 0, i * 47);
                var effect = piece.AddComponent<HitEffect>();
                effect.sprite = piece.AddComponent<SpriteRenderer>();
                effect.sprite.sprite = Pixel;
                effect.sprite.sharedMaterial = Material;
                effect.sprite.color = color;
                effect.sprite.sortingOrder = 150;
                float angle = i * Mathf.PI * 2 / (straw ? 10 : 6);
                effect.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (straw ? 1.7f : 2.5f);
            }
        }
        private void Update()
        {
            remaining -= Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            velocity += Vector3.down * Time.deltaTime * 4;
            sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, Mathf.Clamp01(remaining * 3));
            if (remaining <= 0) Destroy(gameObject);
        }
    }
}
