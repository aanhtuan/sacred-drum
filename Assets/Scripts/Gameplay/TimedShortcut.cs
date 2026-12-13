using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
    public sealed class TimedShortcut : MonoBehaviour
    {
        [SerializeField] private MapCycle cycle;
        [SerializeField] private SpriteRenderer gate;
        [SerializeField] private SpriteRenderer threshold;
        [SerializeField] private AudioSource mechanism;
        [SerializeField] private AudioClip latchSound;
        private BoxCollider2D barrier;
        private Vector3 closedPosition;
        private float raised;
        private bool open;
        private PlayerController player;
        private const float OpenFrom = 74f;
        private const float OpenUntil = 55f;

        private void Start()
        {
            barrier = GetComponent<BoxCollider2D>();
            closedPosition = gate.transform.localPosition;
            player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            bool here = !cycle.IsChanging;
            bool requested = here && Level1Manager.Instance && Level1Manager.Instance.HasKey &&
                cycle.Remaining <= OpenFrom && cycle.Remaining > OpenUntil;
            if (!here)
            {
                barrier.enabled = gate.enabled = threshold.enabled = false;
                open = false;
                raised = 0f;
                return;
            }

            if (requested != open && (requested || !IsOccupied()))
            {
                if (mechanism && latchSound) mechanism.PlayOneShot(latchSound, .5f);
                open = requested;
            }
            raised = Mathf.MoveTowards(raised, open ? 1f : 0f, Time.deltaTime * 4f);
            bool blocked = raised < .76f;
            if (barrier.enabled != blocked)
            {
                barrier.enabled = blocked;
                MapNavigation.Instance?.RefreshHazards();
            }
            threshold.enabled = true;
            gate.enabled = true;
            gate.transform.localPosition = closedPosition + Vector3.up * (raised * .68f);
            gate.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, .48f, raised));

            if (player && Vector2.SqrMagnitude(player.transform.position - transform.position) <= 3.3f * 3.3f && !open)
                Level1Manager.Instance?.ShowMessage(Level1Manager.Instance.HasKey ?
                    "Cửa tắt mở khi đồng hồ còn 74–55 giây. Lối vòng luôn đi được." :
                    "Cửa tắt sẽ hoạt động sau khi tìm được chìa khóa.", .25f);
        }

        internal bool Blocks(Vector2 point) => barrier && barrier.enabled && barrier.bounds.Contains(point);

        private bool IsOccupied()
        {
            Vector2 size = Vector2.Scale(barrier.size, transform.lossyScale) + Vector2.one * .12f;
            foreach (var overlap in Physics2D.OverlapBoxAll(transform.TransformPoint(barrier.offset), size, 0f))
            {
                if (overlap.GetComponentInParent<PlayerController>() || overlap.GetComponentInParent<EnemyHealth>())
                    return true;
            }
            return false;
        }
    }
}
