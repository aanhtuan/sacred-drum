using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WhiteStorkGuide : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private GiengLangAdventure adventure;
        [SerializeField] private DinhLangEncounter encounter;
        [SerializeField] private Sprite[] flightFrames;
        [SerializeField] private Sprite fragmentIcon;
        [SerializeField, Min(1f)] private float appearanceDuration = 4f;
        [SerializeField, Range(.1f, 1f)] private float sizeMultiplier = .6f;

        private SpriteRenderer bird;
        private Transform firstFragment;
        private Vector3 velocity;
        private Vector2 followDirection;
        private float appearedAt;
        private float visibleUntil;
        private bool IsFieldGuide => !adventure && !encounter;
        private bool IsWellGuide => adventure && !(encounter && encounter.IsInCourtyard);
        private bool StaysNearby => IsFieldGuide || IsWellGuide;

        private void Start()
        {
            bird = GetComponent<SpriteRenderer>();
            var fragment = FindFirstObjectByType<DrumFragment>();
            if (fragment) firstFragment = fragment.transform;
            transform.localScale *= sizeMultiplier;
            if (!player) { bird.enabled = false; enabled = false; return; }
            followDirection = player.LastFacingDirection;
            bird.enabled = false;
            ShowGuide();
        }

        private void LateUpdate()
        {
            var field = IsFieldGuide ? Level1Manager.Instance : null;
            if (field && (field.State == LevelState.Won || field.State == LevelState.GameOver))
            {
                bird.enabled = false;
                return;
            }

            bool asked = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
            if (asked && Time.timeScale > 0f && !(adventure && adventure.QuizOpen)) ShowGuide();
            if (Time.time >= visibleUntil && !StaysNearby) { bird.enabled = false; return; }

            FollowPlayer();
            UpdateAppearance();
        }

        private void ShowGuide()
        {
            bool wasHidden = !bird.enabled || (!StaysNearby && Time.time >= visibleUntil);
            visibleUntil = Time.time + (StaysNearby ? Mathf.Max(appearanceDuration, 5.5f) : appearanceDuration);
            if (wasHidden)
            {
                appearedAt = Time.time;
                followDirection = player.LastFacingDirection;
                transform.position = GetFollowPosition();
                transform.rotation = Quaternion.identity;
                velocity = Vector3.zero;
                bird.color = new Color(1f, 1f, 1f, 0f);
            }
            bird.enabled = true;
        }

        private Vector3 GetFollowPosition()
        {
            float flightTime = Time.time - appearedAt;
            Vector2 side = new(-followDirection.y, followDirection.x);
            Vector2 offset = -followDirection * .9f + side * .22f;
            if (StaysNearby && Mathf.Abs(offset.x) < .65f)
                offset.x = Mathf.Lerp(.65f, -.65f, Mathf.InverseLerp(-.65f, .65f, followDirection.x));
            offset.x += Mathf.Sin(flightTime * 1.8f) * .06f;
            offset.y += .85f + Mathf.Sin(flightTime * 3f) * .08f;
            if (!StaysNearby) offset.y += (1f - Mathf.Clamp01((visibleUntil - Time.time) / .4f)) * .3f;
            return player.transform.position + (Vector3)offset;
        }

        private void FollowPlayer()
        {
            if (player.MoveInput.sqrMagnitude > .01f)
                followDirection = Vector2.Lerp(followDirection, player.MoveInput.normalized,
                    1f - Mathf.Exp(-4f * Time.deltaTime));
            Vector3 desired = GetFollowPosition();
            if ((desired - transform.position).sqrMagnitude > 36f)
            {
                velocity = Vector3.zero;
                transform.position = desired;
            }
            else transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, .32f, 9f, Time.deltaTime);
            if (Mathf.Abs(velocity.x) > .15f) bird.flipX = velocity.x < 0f;
            float bank = Mathf.Clamp(velocity.y * (bird.flipX ? -3f : 3f), -8f, 8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, bank),
                1f - Mathf.Exp(-5f * Time.deltaTime));
        }

        private void UpdateAppearance()
        {
            if (flightFrames != null && flightFrames.Length > 0)
            {
                int cycleLength = Mathf.Max(1, flightFrames.Length * 2 - 2);
                int frame = Mathf.FloorToInt((Time.time - appearedAt) * 7f) % cycleLength;
                bird.sprite = flightFrames[frame < flightFrames.Length ? frame : cycleLength - frame];
            }
            Transform fragment = adventure && adventure.PuzzleSolved && !adventure.HasFragment ? adventure.Fragment : firstFragment;
            bool nearFragment = fragment && fragment.gameObject.activeInHierarchy &&
                Vector2.Distance(player.transform.position, fragment.position) < 4f;
            Color tint = nearFragment ? new Color(1f, .95f, .62f) : Color.white;
            float alpha = (Time.time - appearedAt) / .2f;
            if (!StaysNearby) alpha = Mathf.Min(alpha, (visibleUntil - Time.time) / .4f);
            tint.a = Mathf.SmoothStep(0f, 1f, alpha);
            bird.color = tint;
        }
    }
}
