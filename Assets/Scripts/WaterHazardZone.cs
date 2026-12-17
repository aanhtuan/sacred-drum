using System.Collections;
using UnityEngine;
using SacredDrum.Gameplay;

[RequireComponent(typeof(Collider2D))]
public class WaterHazardZone : MonoBehaviour
{
    [Header("Hiệu ứng làm chậm khi lội nước")]
    [Range(0.15f, 1f)]
    public float speedMultiplier = 0.35f; // Đi còn 35% tốc độ bình thường

    [Header("Áp lực / sát thương theo thời gian trong nước")]
    public float hazardTickInterval = 1.0f;
    public float hazardDamagePerTick = 0f; // Để 0 nếu chưa có hệ thống máu, hoặc > 0 nếu có hàm TakeDamage

    [Header("Âm thanh lội nước")]
    public AudioSource sfxSource;
    public AudioClip footstepWaterClip;
    public float stepSoundInterval = 0.35f;
    [SerializeField] private RiverDrain riverDrain;

    private PlayerController activePlayer;
    private Rigidbody2D targetRb;
    private Coroutine hazardRoutine;
    private Coroutine stepRoutine;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private PlayerController FindPlayer(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerController>();
        }
        return player;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryWetPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (riverDrain) TryWetPlayer(other);
    }

    private void TryWetPlayer(Collider2D other)
    {
        var player = FindPlayer(other);
        if (player == null) return;
        if (riverDrain && !riverDrain.IsWetAt(other.bounds.center))
        {
            if (activePlayer == player) ResetPlayerState();
            return;
        }
        if (activePlayer == player) return;

        activePlayer = player;
        targetRb = player.GetComponent<Rigidbody2D>();

        // Giảm tốc độ thật sự thông qua PlayerController
        activePlayer.SetSpeedMultiplier(speedMultiplier);

        if (hazardRoutine == null && hazardDamagePerTick > 0f)
        {
            hazardRoutine = StartCoroutine(HazardOverTimeRoutine());
        }

        if (stepRoutine == null && footstepWaterClip != null)
        {
            stepRoutine = StartCoroutine(WaterStepRoutine());
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var player = FindPlayer(other);
        if (player == null || player != activePlayer) return;

        ResetPlayerState();
    }

    private void OnDisable()
    {
        ResetPlayerState();
    }

    private void ResetPlayerState()
    {
        StopRoutines();

        if (activePlayer != null)
        {
            // Trả lại tốc độ bình thường (1f) khi rời khỏi vùng nước
            activePlayer.SetSpeedMultiplier(1f);
            activePlayer = null;
        }

        targetRb = null;
    }

    private IEnumerator HazardOverTimeRoutine()
    {
        var wait = new WaitForSeconds(hazardTickInterval);
        while (activePlayer != null)
        {
            yield return wait;
            if (activePlayer == null) yield break;

            activePlayer.GetComponent<PlayerHealthAndScore>()?.TakeDamage(Mathf.CeilToInt(hazardDamagePerTick), water: true);
        }
    }

    private IEnumerator WaterStepRoutine()
    {
        var wait = new WaitForSeconds(stepSoundInterval);
        while (activePlayer != null)
        {
            bool isMoving = targetRb != null && targetRb.linearVelocity.magnitude > 0.1f;
            if (isMoving && sfxSource != null && footstepWaterClip != null)
            {
                sfxSource.PlayOneShot(footstepWaterClip);
            }
            yield return wait;
        }
    }

    private void StopRoutines()
    {
        if (hazardRoutine != null)
        {
            StopCoroutine(hazardRoutine);
            hazardRoutine = null;
        }
        if (stepRoutine != null)
        {
            StopCoroutine(stepRoutine);
            stepRoutine = null;
        }
    }
}
