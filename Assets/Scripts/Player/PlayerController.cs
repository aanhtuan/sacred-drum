using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 4f;
        [SerializeField] private InputActionAsset inputActions;

        private Rigidbody2D body;
        private InputAction moveAction;
        private float speedMultiplier = 1f;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LastFacingDirection { get; private set; } = Vector2.down;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            if (inputActions != null)
            {
                var foundAction = inputActions.FindAction("Player/Move", false);
                if (foundAction != null)
                {
                    moveAction = foundAction.Clone();
                }
                else
                {
                    Debug.LogError("Không tìm thấy action 'Player/Move' trong InputActionAsset.", this);
                }
            }
            else
            {
                Debug.LogError("PlayerController yêu cầu gán InputActionAsset.", this);
            }
        }

        private void OnEnable()
        {
            moveAction?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            speedMultiplier = 1f;
            MoveInput = Vector2.zero;

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
        }

        private void Update()
        {
            MoveInput = moveAction == null
                ? Vector2.zero
                : Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

            if (MoveInput.sqrMagnitude > 0.001f)
            {
                LastFacingDirection = Mathf.Abs(MoveInput.x) > Mathf.Abs(MoveInput.y)
                    ? new Vector2(Mathf.Sign(MoveInput.x), 0f)
                    : new Vector2(0f, Mathf.Sign(MoveInput.y));
            }
        }

        private void FixedUpdate()
        {
            if (body == null) return;
            body.linearVelocity = MoveInput * (moveSpeed * speedMultiplier);
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Max(0f, multiplier);
        }

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
        }
    }
}