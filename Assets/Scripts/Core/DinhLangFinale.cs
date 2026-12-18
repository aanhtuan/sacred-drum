using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed partial class DinhLangEncounter
    {
        private const float JoinTime = 2.65f;
        private const float FinaleDuration = 16f;
        private Sprite pairedPieces;
        private readonly List<Sprite> finaleSprites = new();
        internal bool InFinale => phase == Phase.Ending;
        private string FinaleLine => (FinaleDuration - remaining) switch
        {
            < JoinTime => "Từ trong gùi, hai mảnh đồng cùng ngân lên.",
            < 5f => "Một tiếng trống vang xa. Tà khí tan khỏi mái đình.",
            < 7.6f => "“Mẹ ơi… con nhớ đường về nhà rồi!”",
            < 10f => "“Lúa! Mẹ nhớ ra tên con rồi, Lúa ơi!”",
            _ => "An Mộc lại bình yên. Ngoài đồng, mùa gặt vừa sang."
        };

        private float nextSaveAttempt;

        private void RestoreDrum()
        {
            if (phase != Phase.Defeated || !DrumFragments.HasBoth) return;
            if (Time.unscaledTime < nextSaveAttempt) return;
            if (!CampaignRun.Current.TryFinish(player.GetComponent<FieldInventory>()))
            {
                Notify("Chưa lưu được kết quả. Hãy kiểm tra bộ nhớ. Đang thử lại…");
                nextSaveAttempt = Time.unscaledTime + 2.5f;
                return;
            }
            SetPhase(Phase.Ending, FinaleDuration);
            messageTime = 0;
            fragments.SetActive(false);
            player.GetComponent<PlayerCombat>()?.ResetAttack();
            player.SetInputBlocked(true);
            player.FaceAttack(Vector2.up);
            levelCamera.enabled = false;
            StartCoroutine(Reunite());
        }

        private Sprite Slice(Texture2D texture, Rect rect, float ppu)
        {
            var sprite = Sprite.Create(texture, rect, Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            finaleSprites.Add(sprite);
            return sprite;
        }

        private void ReleaseFinaleSprites()
        {
            foreach (var sprite in finaleSprites) Destroy(sprite);
            finaleSprites.Clear();
        }

        private SpriteRenderer Actor(string label, Sprite sprite, int order)
        {
            var actor = new GameObject(label).AddComponent<SpriteRenderer>();
            actor.transform.SetParent(transform, false);
            actor.sprite = sprite;
            actor.sharedMaterial = restoredDrum.sharedMaterial;
            actor.sortingOrder = order;
            return actor;
        }

        private IEnumerator Reunite()
        {
            Vector3 altar = restoredDrum.transform.position;
            Vector3 from = player.transform.position;
            Vector3 beside = altar + new Vector3(-1.36f, -1.38f);
            Vector3 cameraStart = view.transform.position;
            Vector3 focus = new(altar.x, altar.y - .64f, cameraStart.z);
            float startSize = view.orthographicSize;
            var halves = new SpriteRenderer[2];
            Rect rect = pairedPieces.rect;
            rect.width *= .5f;
            for (int i = 0; i < halves.Length; i++)
            {
                halves[i] = Actor("Mảnh đồng " + i, Slice(pairedPieces.texture, rect, pairedPieces.pixelsPerUnit), 170);
                rect.x += rect.width;
            }
            for (float age = 0; age < JoinTime; age += Time.deltaTime)
            {
                float step = Mathf.SmoothStep(0, 1, age / .65f);
                body.position = Vector3.Lerp(from, beside, step);
                float zoom = Mathf.SmoothStep(0, 1, age / 1.5f);
                view.orthographicSize = Mathf.Lerp(startSize, 3.25f, zoom);
                view.transform.position = Vector3.Lerp(cameraStart, focus, zoom);
                float t = Mathf.SmoothStep(0, 1, (age - .35f) / (JoinTime - .35f));
                float arc = Mathf.Sin(t * Mathf.PI);
                for (int i = 0; i < halves.Length; i++)
                {
                    float side = i == 0 ? -1 : 1;
                    var piece = halves[i].transform;
                    piece.position = Vector3.Lerp(player.transform.position + Vector3.up * .76f, altar, t)
                        + Vector3.up * (arc * 1.85f) + Vector3.right * (side * (arc * 1.58f + t * .24f));
                    piece.localScale = Vector3.one * Mathf.SmoothStep(0, 1, age / .65f);
                    piece.rotation = Quaternion.Euler(0, 0, side * (1 - t) * 115f);
                }
                yield return null;
            }

            foreach (var piece in halves) Destroy(piece.gameObject);
            DrumFragments.Clear(DrumFragmentId.Both);
            // Clear the roads for the wide shot without awarding kills or loot.
            if (traps != null)
                foreach (var trap in traps)
                    if (trap) trap.gameObject.SetActive(false);
            foreach (var enemy in FindObjectsByType<EnemyHealth>())
                if (enemy.gameObject.scene == gameObject.scene) enemy.gameObject.SetActive(false);
            restoredDrum.enabled = true;
            restoredDrum.sortingOrder = 145;
            view.backgroundColor = daylightBackground;
            if (drumSound) sound.PlayOneShot(drumSound);
            HitEffect.Create(altar, GoldLight, false);
            if (dawn && transition) StartCoroutine(ChangeLight(dawn, 2.4f));
            else courtyardBackdrop.color = daylightCourtyard;
            yield return VillageAwakens(altar, focus);
        }

        private IEnumerator VillageAwakens(Vector3 altar, Vector3 focus)
        {
            var atlas = Resources.Load<Texture2D>("FieldArt/AnMocReunion");
            atlas.filterMode = FilterMode.Point;
            var shade = Slice(atlas, new Rect(384, 64, 64, 64), 48);
            var people = new SpriteRenderer[6];
            var poses = new Sprite[6, 2];
            var spirits = new SpriteRenderer[6];
            var glints = new SpriteRenderer[6];
            var star = Resources.Load<Sprite>("FieldArt/BronzeSun");
            Vector3[] gathering = {
                new(-3.15f, -.6f), new(-2.42f, -.66f),
                new(2.5f, -.7f), new(3.3f, -.78f),
                new(-.48f, -2.7f), new(.48f, -2.7f)
            };
            for (int i = 0; i < people.Length; i++)
            {
                for (int j = 0; j < 2; j++)
                    poses[i,j] = Slice(atlas, new Rect(64 * i, 64 * (1-j), 64, 64), i == 1 || i == 3 ? 62 : 46);
                people[i] = Actor("Người An Mộc " + i, poses[i,0], 152 + i);
                people[i].flipX = i % 2 == 1;
                spirits[i] = Actor("Tà khí", shade, 163);
                glints[i] = Actor("Ký ức", star, 164);
            }

            var ring = new GameObject("Tiếng trống").AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.sharedMaterial = HitEffect.Material;
            ring.loop = true;
            ring.positionCount = 80;
            ring.sortingOrder = 144;
            ring.startWidth = ring.endWidth = .065f;
            for (float age = 0; InFinale; age += Time.deltaTime)
            {
                float zoom = Mathf.SmoothStep(0, 1, age / 3.4f);
                view.orthographicSize = Mathf.Lerp(3.25f, 5.1f, zoom);
                view.transform.position = focus + Vector3.down * (.4f * zoom);
                // Keep the reunion readable before pulling back over the river.
                float panorama = Mathf.SmoothStep(0, 1, (age - 6.15f) / 5.9f);
                if (panorama > 0)
                {
                    var village = courtyardBackdrop.bounds;
                    float wide = .994f * Mathf.Min(village.extents.y, village.extents.x / view.aspect);
                    var center = new Vector3(village.center.x, village.center.y + .42f * (village.extents.y - wide), focus.z);
                    view.transform.position = Vector3.Lerp(view.transform.position, center, panorama);
                    view.orthographicSize = Mathf.Lerp(view.orthographicSize, wide, panorama);
                }
                float wave = Mathf.Clamp01(age / 2.25f);
                ring.enabled = wave < 1;
                if (ring.enabled)
                {
                    ring.startColor = ring.endColor = new Color(1, .81f, .32f, 1 - wave);
                    for (int k = 0; k < ring.positionCount; k++)
                    {
                        float angle = k * Mathf.PI * 2 / ring.positionCount;
                        ring.SetPosition(k, altar + new Vector3(Mathf.Cos(angle), .72f * Mathf.Sin(angle)) * (1 + 10 * wave));
                    }
                }
                for (int i = 0; i < people.Length; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1;
                    float fade = Mathf.Clamp01((age - .14f * i) / 1.45f);
                    var smoke = spirits[i];
                    smoke.transform.position = altar + new Vector3(side * (1.45f + i * .35f + fade),
                        .45f - i * .48f + 2.1f * fade);
                    smoke.color = new Color(1, 1, 1, .88f * (1 - fade));
                    smoke.transform.localScale = Vector3.one * (1 - fade);
                    var villager = people[i];
                    float walk = Mathf.SmoothStep(0, 1, (age - 2.65f - i * .19f) / 2.15f);
                    float stride = Mathf.Sin(age * 14 + i);
                    villager.color = new Color(1, 1, 1, Mathf.Clamp01((age - 1.35f - i * .12f) * 1.9f));
                    villager.sprite = poses[i, walk > 0 && walk < 1 ? (stride > 0 ? 1 : 0) : walk >= 1 ? 1 : 0];
                    var offset = gathering[i] + Vector3.right * (side * (1 - walk) * 1.42f);
                    offset.y += .075f * Mathf.Abs(stride) * Mathf.Sin(walk * Mathf.PI);
                    villager.transform.position = altar + offset;
                    float glow = Mathf.Clamp01((age - 1.95f - i * .18f) / 1.7f);
                    glints[i].transform.position = villager.transform.position + Vector3.up * (.96f + .4f * glow);
                    glints[i].transform.localScale = Vector3.one * (.44f * Mathf.Sin(glow * Mathf.PI) / star.bounds.size.y);
                }
                yield return null;
            }
        }
    }
}
