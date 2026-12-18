using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController), typeof(Animator), typeof(SpriteRenderer))]
    public sealed class MinhSpriteAnimation : MonoBehaviour
    {
        internal const float DefeatDuration = .6f;
        private const float DefeatBlinkInterval = .12f;

        private readonly Dictionary<string, float> durations = new Dictionary<string, float>();
        private PlayerController movement;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private float actionUntil;
        private string currentState;
        public string CurrentState => currentState;
        private float defeatedAt;
        private float animatorSpeedBeforeDefeat;
        private bool defeated;
        private bool wasRenderingOff;
        private SpriteRenderer airborne;
        private readonly SpriteRenderer[] daze = new SpriteRenderer[3];
        private float impactTime, impactDuration, lean;
        private bool launched, spinning, landed;
        private Color beforeImpact;

        internal void PlayBossHit(float stun, bool launch, bool spin, float horizontal)
        {
            if (defeated) return;
            EndImpact();
            impactTime = Time.time;
            impactDuration = launch ? stun : .28f;
            launched = launch;
            landed = false;
            spinning = spin;
            lean = horizontal < 0 ? 1f : -1f;
            beforeImpact = TryGetComponent<DamageFlash>(out var flash) ? flash.NormalColor : spriteRenderer.color;
            if (launch)
            {
                if (!airborne)
                {
                    airborne = CreateVisual("Minh airborne");
                    airborne.sharedMaterial = spriteRenderer.sharedMaterial;
                    for (int i = 0; i < daze.Length; i++)
                    {
                        daze[i] = CreateVisual("Stun spark");
                        daze[i].sprite = HitEffect.Pixel;
                        daze[i].color = new Color(1f, .84f, .19f);
                        daze[i].transform.localScale = new Vector3(.075f, .075f, 1f);
                        daze[i].transform.localRotation = Quaternion.Euler(0, 0, 45);
                    }
                }
                PlayAction("Jump", 3.4f);
                spriteRenderer.forceRenderingOff = true;
            }
            DrawImpact(0);
        }

        private SpriteRenderer CreateVisual(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var visual = child.AddComponent<SpriteRenderer>();
            visual.sortingLayerID = spriteRenderer.sortingLayerID;
            return visual;
        }

        private void DrawImpact(float elapsed)
        {
            var tint = elapsed < .26f && Mathf.FloorToInt(elapsed / .065f) % 2 == 0
                ? new Color(1f, .55f, .44f, 1f) : beforeImpact;
            if (!launched) { spriteRenderer.color = tint; return; }

            // Only lift the art. Ground collisions still constrain the horizontal push.
            float t = Mathf.Clamp01(elapsed / Mathf.Min(.46f, impactDuration));
            float flight = 1f - Mathf.Pow(1f - t, 1.28f);
            float arc = 4f * flight * (1f - flight);
            float scale = Mathf.Abs(transform.lossyScale.y);
            float settle = Mathf.Clamp01((elapsed - .46f) / Mathf.Max(.06f, impactDuration - .46f));
            float landing = Mathf.Sin(settle * Mathf.PI);
            float lift = arc * (spinning ? .72f : .47f);
            if (!landed && t >= 1f)
            {
                landed = true;
                HitEffect.Create(transform.position, new Color(.87f, .69f, .46f), false);
            }
            airborne.enabled = spriteRenderer.enabled;
            airborne.color = tint;
            airborne.sprite = spriteRenderer.sprite;
            airborne.flipX = spriteRenderer.flipX;
            airborne.sortingOrder = Mathf.Max(151, spriteRenderer.sortingOrder + 1);
            airborne.transform.localScale = new Vector3(1f + .10f * landing, 1f - .13f * landing, 1);
            airborne.transform.localPosition = Vector3.up * (lift / scale);
            airborne.transform.localRotation = Quaternion.Euler(0, 0, lean * (spinning ? 360f * Mathf.SmoothStep(0, 1, t) : 19f * arc - 5f * landing));
            for (int i = 0; i < daze.Length; i++)
            {
                float angle = elapsed * 10f + i * Mathf.PI * 2f / daze.Length;
                var spark = daze[i];
                spark.enabled = airborne.enabled;
                spark.sortingOrder = airborne.sortingOrder + 1;
                spark.transform.localPosition = new Vector3(.33f * Mathf.Cos(angle),
                    lift + 1.13f + .1f * Mathf.Sin(angle), 0) / scale;
            }
        }

        private void EndImpact()
        {
            if (impactDuration <= 0f) return;
            impactDuration = 0f;
            spriteRenderer.color = beforeImpact;
            if (!launched) return;
            spriteRenderer.forceRenderingOff = false;
            airborne.enabled = false;
            foreach (var spark in daze) spark.enabled = false;
            actionUntil = 0f;
            Play("Idle", true);
        }

        private void Awake()
        {
            movement = GetComponent<PlayerController>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => CacheDurations();

        private void CacheDurations()
        {
            if (animator == null) animator = GetComponent<Animator>();
            durations.Clear();
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                durations[clip.name] = clip.length;
        }

        private void LateUpdate()
        {
            if (defeated)
            {
                int interval = Mathf.FloorToInt((Time.time - defeatedAt) / DefeatBlinkInterval);
                spriteRenderer.forceRenderingOff = wasRenderingOff || interval % 2 != 0;
                return;
            }
            if (impactDuration > 0f)
            {
                float elapsed = Time.time - impactTime;
                if (elapsed >= impactDuration) EndImpact();
                else
                {
                    if (launched && elapsed >= Mathf.Min(.46f, impactDuration)) Play("Idle");
                    DrawImpact(elapsed);
                    if (launched) return;
                }
            }
            if (!movement.CanControl) return;
            if (movement.JumpPressed)
            {
                PlayAction("Jump");
                animator.speed = (actionUntil - Time.time) / PlayerController.JumpDuration;
                actionUntil = Time.time + PlayerController.JumpDuration;
                return;
            }
            if (Time.time < actionUntil) return;
            if (currentState == "CrouchDown") Play("CrouchHold");
            var keyboard = Keyboard.current;
            bool crouch = keyboard != null && (keyboard.cKey.isPressed || keyboard.leftCtrlKey.isPressed);
            if (crouch)
            {
                if (currentState != "CrouchHold") PlayAction("CrouchDown");
                return;
            }
            if (currentState == "CrouchHold") { PlayAction("CrouchUp"); return; }
            var direction = movement.LastFacingDirection;
            string facing = Mathf.Abs(direction.x) > .01f ? "Side" : direction.y > 0 ? "Up" : "";
            spriteRenderer.flipX = facing == "Side" && direction.x < 0;
            Play((movement.MoveInput.sqrMagnitude > .001f ? "Run" : "Idle") + facing);
        }

        public float Attack(Vector2 direction, float rate = 1f, Vector2? contact = null)
        {
            spriteRenderer.flipX = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) && direction.x < 0f;
            PlayAction("StaffAttack", rate);
            GetComponent<MinhEquipmentVisual>()?.BeginSwing(direction, actionUntil - Time.time, contact);
            return Mathf.Max(0f, actionUntil - Time.time);
        }

        internal void PlayDefeat()
        {
            if (defeated) return;
            EndImpact();
            defeated = true;
            defeatedAt = Time.time;
            wasRenderingOff = spriteRenderer.forceRenderingOff;
            animatorSpeedBeforeDefeat = animator.speed;
            animator.speed = 0f;
        }

        internal void ResetDefeat()
        {
            if (!defeated) return;
            defeated = false;
            spriteRenderer.forceRenderingOff = wasRenderingOff;
            animator.speed = animatorSpeedBeforeDefeat;
            actionUntil = 0f;
            currentState = null;
        }

        private void PlayAction(string state, float rate = 1f)
        {
            // Managed dictionaries are not restored by a Play Mode script reload.
            if (!durations.TryGetValue(state, out float duration))
            {
                CacheDurations();
                if (!durations.TryGetValue(state, out duration))
                {
                    Debug.LogError("Missing Minh animation clip: " + state, this);
                    return;
                }
            }
            Play(state, true);
            animator.speed = rate;
            actionUntil = Time.time + duration / rate;
        }

        private void Play(string state, bool restart = false)
        {
            if (!restart && currentState == state) return;
            currentState = state;
            animator.speed = 1f;
            animator.Play(Animator.StringToHash(state), 0, 0);
        }

        private void OnDisable()
        {
            EndImpact();
            ResetDefeat();
            if (animator) animator.speed = 1f;
            currentState = null;
            actionUntil = 0;
        }
    }
}
