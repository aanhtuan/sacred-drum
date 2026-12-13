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
        private float speedMultiplier = 1f;
        private bool inputBlocked;
        public float WaterSpeed { get; set; } = 1f;
        internal float PuddleSpeed { get; set; } = 1f;
        internal Vector2 CurrentVelocity { get; set; }
        public bool IsStunned => Time.time < stunnedUntil;
        public bool CanControl => !inputBlocked && !GameplayFlow.IsFrozen && Time.timeScale > 0f && Level1Manager.CanPlay && (health == null || !health.IsDead) && (stats == null || stats.currentHP > 0);
        private PlayerHealth health;
        private PlayerHealthAndScore stats;

        public void ClearMotion()
        {
            stunnedUntil = 0;
            MoveInput = Vector2.zero;
            IsSprinting = IsCrouching = AttackPressed = InteractPressed = JumpPressed = false;
            StopMoving();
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
            body.linearVelocity = direction.normalized * 3.5f;
        }
        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction interactAction;
        private InputAction crouchAction;
        private InputAction sprintAction;
        private InputAction jumpAction;

        public Vector2 MoveInput { get; private set; }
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
            if (!CanControl) { ClearMotion(); return; }
            if (moveAction == null) return;

            MoveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            IsSprinting = sprintAction != null && sprintAction.IsPressed() && MoveInput.sqrMagnitude > 0.01f;
            IsCrouching = crouchAction != null && crouchAction.IsPressed();
            AttackPressed = attackAction != null && attackAction.WasPressedThisFrame();
            InteractPressed = interactAction != null && interactAction.WasPressedThisFrame();
            JumpPressed = jumpAction != null && jumpAction.WasPressedThisFrame();
            UpdateFacingDirection();
        }

        private void FixedUpdate()
        {
            if (!CanControl) { StopMoving(); return; }
            if (IsStunned) return;
            float speed = moveSpeed * WaterSpeed * speedMultiplier * PuddleSpeed;
            if (IsSprinting) speed *= sprintMultiplier;
            if (IsCrouching) speed *= crouchMultiplier;
            body.linearVelocity = MoveInput * speed + CurrentVelocity;
        }

        private void UpdateFacingDirection()
        {
            if (MoveInput.sqrMagnitude < 0.001f) return;
            LastFacingDirection = Mathf.Abs(MoveInput.x) > Mathf.Abs(MoveInput.y)
                ? new Vector2(Mathf.Sign(MoveInput.x), 0f)
                : new Vector2(0f, Mathf.Sign(MoveInput.y));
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
