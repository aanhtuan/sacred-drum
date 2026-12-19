using UnityEngine;

namespace SacredDrum.Gameplay
{
    public enum EncounterState { NotStarted, Active, Completed }
    public sealed class EncounterGroup : MonoBehaviour
    {
        [SerializeField] private string encounterTitle;
        [SerializeField] private EnemyHealth[] members;
        [SerializeField] private Vector2 retryPosition;
        [SerializeField] private float activationRange = 4f;
        private Vector3[] homes;
        private PlayerController player;
        public EncounterState State { get; private set; }
        public string Title => encounterTitle;
        public Vector2 RetryPosition => retryPosition;
        public EnemyHealth[] Members => members;
        private void Awake()
        {
            player = FindAnyObjectByType<PlayerController>();
            homes = new Vector3[members.Length];
            for (int i = 0; i < members.Length; i++)
            {
                var member = members[i];
                if (!member) continue;
                homes[i] = member.transform.position;
                member.Group = this;
            }
        }
        private void Update()
        {
            if (State != EncounterState.NotStarted || !player || !player.CanControl) return;
            foreach (var member in members)
                if (member && !member.IsDead && Vector2.Distance(player.transform.position, member.transform.position) < activationRange &&
                    CombatSight.IsClear(player.transform.position, member.transform.position, player.gameObject, member.gameObject))
                { Begin(); break; }
        }
        public void Begin()
        {
            if (State != EncounterState.NotStarted) return;
            State = EncounterState.Active;
            Level1Manager.Instance?.ShowMessage(encounterTitle);
        }
        internal void OnMemberDied(Vector3 position)
        {
            if (State == EncounterState.Completed) return;
            foreach (var member in members) if (member && !member.IsDead) return;
            State = EncounterState.Completed;
            if (Level1Manager.Instance)
                Level1Manager.Instance.ShowMessage(encounterTitle + " đã yên. Tiến độ đã được lưu.");
            else
                FindAnyObjectByType<GiengLangAdventure>()?.NotifyEncounterCleared();
            // A guarded crossing rewards exploration once, even if guards later revive.
            if (members.Length > 1 && player && player.TryGetComponent<FieldInventory>(out var inventory))
                FieldLoot.DropSoul(inventory, position, true);
        }
        internal void RestoreCompleted()
        {
            State = EncounterState.Completed;
            foreach (var member in members)
                if (member && !member.GetComponent<WaterSpiritGuard>()) member.gameObject.SetActive(false);
        }

        public void ResetAttempt()
        {
            if (State != EncounterState.Active) return;
            for (int i = 0; i < members.Length; i++)
            {
                var member = members[i];
                if (!member) continue;
                if (member.IsDead && member.TryGetComponent<WaterSpiritGuard>(out var guard) && guard.CanRespawn)
                    continue;
                member.ResetForRetry(homes[i]);
            }
            State = EncounterState.NotStarted;
        }
        public static Vector2? RetryFailed()
        {
            Vector2? retry = null;
            var player = FindAnyObjectByType<PlayerController>();
            float nearest = float.PositiveInfinity;
            foreach (var group in FindObjectsByType<EncounterGroup>())
            {
                if (group.State != EncounterState.Active) continue;
                float distance = player ? ((Vector2)player.transform.position - group.retryPosition).sqrMagnitude : 0f;
                if (distance < nearest) { nearest = distance; retry = group.retryPosition; }
                group.ResetAttempt();
            }
            return retry;
        }
    }
}
