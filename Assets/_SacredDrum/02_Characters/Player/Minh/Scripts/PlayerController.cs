using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 4f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 1.35f;
        [SerializeField, Range(0.1f, 1f)] private float crouchMultiplier = 0.55f;
        [SerializeField] private InputActionAsset inputActions;

        private Rigidbody2D body;
        private float stunnedUntil;
        private float dashUntil, dashReadyAt, jumpUntil, jumpReadyAt;
        private Vector2 dashDirection;
        internal const float JumpDuration = .52f;
        public bool IsAirborne => Time.time < jumpUntil && !IsStunned;
        public bool IsDashing => Time.time < dashUntil && !IsStunned;
        public float DashCooldown => Mathf.Max(0, dashReadyAt - Time.time);
        private float impactPushStart, impactPushDuration;
        private Vector2 impactPush;

        internal void ReactToBoss(Vector2 direction, float stun, bool launch, bool spin = false)
        {
            if (direction.sqrMagnitude < .001f) direction = -LastFacingDirection;
            direction.Normalize();
            dashUntil = jumpUntil = 0;
            stunnedUntil = Time.time + stun;
            impactPushStart = Time.time;
            impactPushDuration = launch ? .42f : .19f;
            impactPush = direction * (launch ? 8.6f : 5.2f);
            body.linearVelocity = Vector2.zero;
            GetComponent<MinhSpriteAnimation>()?.PlayBossHit(stun, launch, spin, direction.x);
            CombatFeedback.Impact(false);
            GameplayFlow.HitStop(launch ? .065f : .035f);
        }
        private float speedMultiplier = 1f;
        private bool inputBlocked;
        public float WaterSpeed { get; set; } = 1f;
        internal float PuddleSpeed { get; set; } = 1f;
        internal Vector2 CurrentVelocity { get; set; }
        public bool IsStunned => Time.time < stunnedUntil;
        public bool CanControl => !inputBlocked && !GameplayFlow.IsFrozen && Time.timeScale > 0f && Level1Manager.CanPlay && (health == null || !health.IsDead) && (stats == null || stats.currentHP > 0);
        private PlayerHealth health;
        private PlayerHealthAndScore stats;
        private FieldInventory inventory;
        private Transform opponent;
        private float spacingUntil, spacing;

        internal void KeepDistance(Transform target, float radius, float seconds)
        {
            opponent = target;
            spacing = radius;
            spacingUntil = Time.time + seconds;
        }

        public void ClearMotion()
        {
            opponent = null;
            dashUntil = jumpUntil = stunnedUntil = impactPushDuration = 0;
            MoveInput = Vector2.zero;
            IsSprinting = IsCrouching = AttackPressed = InteractPressed = JumpPressed = false;
            StopMoving();
        }

        private float iceReadyAt;
        internal void FreezeByWater()
        {
            if (Time.time < iceReadyAt) return;
            iceReadyAt = Time.time + 4f;
            impactPushDuration = 0;
            StopFor(.65f);
            StartCoroutine(Thaw());
        }

        private System.Collections.IEnumerator Thaw()
        {
            var visual = GetComponent<SpriteRenderer>();
            if (!visual) yield break;
            Color original = visual.color;
            Color ice = new Color(.28f, .85f, 1f);
            visual.color = ice;
            yield return new WaitForSeconds(.65f);
            if (visual && visual.color == ice) visual.color = original;
        }

        public void StopFor(float seconds)
        {
            stunnedUntil = Time.time + seconds;
            body.linearVelocity = Vector2.zero;
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Max(0f, multiplier);
        }

        public void SetInputBlocked(bool blocked)
        {
            inputBlocked = blocked;
            if (blocked) ClearMotion();
        }

        public void KnockBack(Vector2 direction)
        {
            stunnedUntil = Time.time + .22f;
            impactPushStart = Time.time;
            impactPushDuration = .21f;
            impactPush = direction.normalized * 6f;
            body.linearVelocity = impactPush;
        }
        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction interactAction;
        private InputAction crouchAction;
        private InputAction sprintAction;
        private InputAction jumpAction;

        public Vector2 MoveInput { get; private set; }
        internal void FaceAttack(Vector2 aim)
        {
            LastFacingDirection = Mathf.Abs(aim.x) > Mathf.Abs(aim.y)
                ? Vector2.right * Mathf.Sign(aim.x) : Vector2.up * Mathf.Sign(aim.y);
        }

        public Vector2 LastFacingDirection { get; private set; } = Vector2.down;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool JumpPressed { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<PlayerHealth>();
            stats = GetComponent<PlayerHealthAndScore>();
            inventory = GetComponent<FieldInventory>();
            if (inputActions == null)
            {
                Debug.LogError("PlayerController needs an Input Action Asset.", this);
                return;
            }

            moveAction = CloneAction("Move");
            attackAction = CloneAction("Attack");
            interactAction = CloneAction("Interact");
            crouchAction = CloneAction("Crouch");
            sprintAction = CloneAction("Sprint");
            jumpAction = CloneAction("Jump");
        }

        private void Start()
        {
            if (!inventory) inventory = GetComponent<FieldInventory>();
        }

        private InputAction CloneAction(string actionName)
        {
            return inputActions.FindAction("Player/" + actionName, true).Clone();
        }

        private void OnEnable()
        {
            EnableActions(true);
        }

        private void OnDisable()
        {
            EnableActions(false);
            speedMultiplier = 1f;
            PuddleSpeed = 1f;
            CurrentVelocity = Vector2.zero;
            MoveInput = Vector2.zero;
            StopMoving();
        }

        private void OnDestroy()
        {
            DisposeAction(moveAction);
            DisposeAction(attackAction);
            DisposeAction(interactAction);
            DisposeAction(crouchAction);
            DisposeAction(sprintAction);
            DisposeAction(jumpAction);
        }

        private void Update()
        {
            if (GameplayFlow.IsFrozen)
            {
                AttackPressed = InteractPressed = JumpPressed = false;
                return;
            }
            if (!CanControl) { ClearMotion(); return; }
            if (moveAction == null) return;

            MoveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            IsSprinting = sprintAction != null && sprintAction.IsPressed() && MoveInput.sqrMagnitude > 0.01f;
            IsCrouching = crouchAction != null && crouchAction.IsPressed();
            AttackPressed = attackAction != null && attackAction.WasPressedThisFrame();
            InteractPressed = interactAction != null && interactAction.WasPressedThisFrame();
            UpdateFacingDirection();
            JumpPressed = false;
            if (IsStunned || IsCrouching || IsDashing || IsAirborne || impactPushDuration > 0) return;
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame && Time.time >= dashReadyAt)
            {
                dashDirection = MoveInput.sqrMagnitude > .01f ? MoveInput.normalized : LastFacingDirection;
                dashUntil = Time.time + .16f;
                dashReadyAt = Time.time + 1.6f;
            }
            else if (jumpAction != null && jumpAction.WasPressedThisFrame() && Time.time >= jumpReadyAt)
            {
                JumpPressed = true;
                jumpUntil = Time.time + JumpDuration;
                jumpReadyAt = Time.time + .85f;
            }
        }

        private void FixedUpdate()
        {
            if (!CanControl) { StopMoving(); return; }
            if (impactPushDuration > 0f)
            {
                float progress = (Time.time - impactPushStart) / impactPushDuration;
                body.linearVelocity = impactPush * Mathf.Pow(Mathf.Clamp01(1f - progress), 1.5f);
                if (progress >= 1f) impactPushDuration = 0f;
            }
            if (IsStunned) return;
            if (IsDashing)
            {
                body.linearVelocity = dashDirection * 12f;
                return;
            }
            float speed = moveSpeed * WaterSpeed * speedMultiplier * PuddleSpeed;
            if (inventory) speed *= inventory.MoveMultiplier;
            if (IsSprinting) speed *= sprintMultiplier;
            if (IsCrouching) speed *= crouchMultiplier;
            Vector2 step = MoveInput * speed;
            if (opponent && opponent.gameObject.activeInHierarchy && Time.time < spacingUntil)
            {
                // Only trim the inward step. Sidestepping, retreat, dash and knockback stay free.
                Vector2 delta = (Vector2)opponent.position - body.position;
                float allowed = Mathf.Max(0, delta.magnitude - spacing) / Time.fixedDeltaTime;
                Vector2 toward = delta.normalized;
                step -= toward * Mathf.Max(0, Vector2.Dot(step, toward) - allowed);
            }
            body.linearVelocity = step + CurrentVelocity;
        }

        private void UpdateFacingDirection()
        {
            if (MoveInput.sqrMagnitude < 0.001f) return;
            FaceAttack(MoveInput);
        }

        private void EnableActions(bool enabled)
        {
            SetActionEnabled(moveAction, enabled);
            SetActionEnabled(attackAction, enabled);
            SetActionEnabled(interactAction, enabled);
            SetActionEnabled(crouchAction, enabled);
            SetActionEnabled(sprintAction, enabled);
            SetActionEnabled(jumpAction, enabled);
        }

        private static void SetActionEnabled(InputAction action, bool enabled)
        {
            if (action == null) return;
            if (enabled) action.Enable(); else action.Disable();
        }

        private static void DisposeAction(InputAction action)
        {
            action?.Dispose();
        }

        private void StopMoving()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            sprintMultiplier = Mathf.Max(1f, sprintMultiplier);
            crouchMultiplier = Mathf.Clamp(crouchMultiplier, 0.1f, 1f);
        }
    }
}
