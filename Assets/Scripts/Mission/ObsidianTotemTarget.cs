using System;
using UnityEngine;

/// <summary>
/// Destructible Cult Obsidian Mana-Totem in Zone C (West Watchtower Ruin).
/// Channels dark violet mana toward the bridge barricade; shattering it notifies ColdWelcomeMissionManager.
/// </summary>
public class ObsidianTotemTarget : MonoBehaviour
{
    public static event Action OnTotemShattered;

    [SerializeField] private float pulseSpeed = 3.8f;
    private EnemyHealth health;
    private SpriteRenderer sr;
    private Vector3 baseScale;
    private bool notified = false;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        float pulse = 1f + 0.055f * Mathf.Sin(Time.time * pulseSpeed);
        transform.localScale = baseScale * pulse;
        if (sr != null)
        {
            float glow = 0.85f + 0.15f * Mathf.Sin(Time.time * pulseSpeed * 1.4f);
            sr.color = new Color(0.78f * glow, 0.36f * glow, 1f, 1f);
        }
    }

    private void OnDestroy()
    {
        if (notified || !Application.isPlaying) return;
        if (health != null && health.currentHealth <= 0)
        {
            notified = true;
            MagicCastVfx.SpawnImpactRing(transform.position, 2.8f, new Color(0.75f, 0.28f, 1f, 1f), 0.35f);
            MagicCastVfx.SpawnImpactBurst(transform.position, new Color(0.72f, 0.25f, 1f, 1f), Color.white, 24, ParticleShapeKind.FlameWisp);
            if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.75f);
            OnTotemShattered?.Invoke();
        }
    }
}
