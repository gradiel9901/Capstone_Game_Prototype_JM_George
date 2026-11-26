using System.Collections;
using UnityEngine;

/// <summary>
/// Animated Cultist enemy AI (Idle, Walk, Run, Attack/Hex-Cast, Death) using Cultist_Sheet.png.
/// Supports both Melee Cultist (Scout/Zealot) and Ranged Hex-Caster variants.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public class CultistAI : MonoBehaviour
{
    public enum State { Idle, Walk, Run, Attack, Death }

    [Header("Role")]
    [SerializeField] private bool isHexCaster = false;
    [SerializeField] private float aggroRange = 5.0f;
    [SerializeField] private float leashRange = 9.5f;
    [SerializeField] private float attackRange = 1.65f;
    [SerializeField] private float moveSpeed = 2.65f;
    [SerializeField] private float attackCooldown = 1.35f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float animFps = 9f;

    [Header("Sprites (Sliced from Cultist_Sheet.png)")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] deathFrames;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private EnemyHealth health;
    private Knockback knockback;

    private State currentState = State.Idle;
    private float animTimer = 0f;
    private int frameIdx = 0;
    private float attackTimer = 0f;
    private bool isAttacking = false;
    private Vector3 homePos;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<EnemyHealth>();
        knockback = GetComponent<Knockback>();
        homePos = transform.position;
        if (isHexCaster && attackRange < 4.5f) attackRange = 5.4f;
    }

    private void Update()
    {
        if (health != null && health.currentHealth <= 0)
        {
            SetState(State.Death);
            rb.linearVelocity = Vector2.zero;
            UpdateAnimation();
            return;
        }

        attackTimer -= Time.deltaTime;
        UpdateAI();
        UpdateAnimation();
    }

    private void UpdateAI()
    {
        if (VaelDialogueRunner.IsDialogueOpen || PlayerController.Instance == null)
        {
            rb.linearVelocity = Vector2.zero;
            SetState(State.Idle);
            return;
        }

        if (knockback != null && knockback.GettingKnockedBack) return;
        if (isAttacking) return;

        Transform target = PlayerController.Instance.transform;
        Vector2 delta = (Vector2)(target.position - transform.position);
        float dist = delta.magnitude;
        float distFromHome = Vector2.Distance(transform.position, homePos);
        bool damaged = health != null && health.currentHealth < health.MaxHealth;

        // Only aggro once the player comes within close detection distance (or attacks the cultist),
        // and leash back to post if dragged too far from home.
        bool shouldEngage = (dist <= aggroRange || (damaged && dist <= leashRange)) && distFromHome <= leashRange;

        if (shouldEngage)
        {
            if (Mathf.Abs(delta.x) > 0.05f && sr != null)
                sr.flipX = delta.x < 0f;

            if (dist <= attackRange)
            {
                rb.linearVelocity = Vector2.zero;
                if (attackTimer <= 0f)
                {
                    StartCoroutine(AttackRoutine(delta.normalized));
                }
                else
                {
                    SetState(State.Idle);
                }
            }
            else
            {
                SetState(dist > 4.2f ? State.Run : State.Walk);
                rb.linearVelocity = delta.normalized * (dist > 4.2f ? moveSpeed * 1.25f : moveSpeed);
            }
        }
        else
        {
            float homeDist = Vector2.Distance(transform.position, homePos);
            if (homeDist > 0.45f)
            {
                Vector2 dir = ((Vector2)(homePos - transform.position)).normalized;
                if (sr != null && Mathf.Abs(dir.x) > 0.05f) sr.flipX = dir.x < 0f;
                rb.linearVelocity = dir * (moveSpeed * 0.7f);
                SetState(State.Walk);
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                SetState(State.Idle);
            }
        }
    }

    private IEnumerator AttackRoutine(Vector2 dir)
    {
        isAttacking = true;
        attackTimer = attackCooldown;
        rb.linearVelocity = Vector2.zero;
        SetState(State.Attack);

        yield return new WaitForSeconds(0.28f);

        if (health != null && health.currentHealth > 0 && PlayerController.Instance != null)
        {
            if (isHexCaster)
            {
                // Fire a purple dark-magic hex orb toward Vael
                StartCoroutine(HexBoltRoutine(transform.position + new Vector3(0f, 0.25f, 0f), dir));
            }
            else
            {
                float d = Vector2.Distance(transform.position, PlayerController.Instance.transform.position);
                if (d <= attackRange + 0.55f)
                {
                    PlayerHealth.Instance?.TakeDamage(attackDamage, transform);
                    MagicCastVfx.SpawnImpactBurst(PlayerController.Instance.transform.position, new Color(0.75f, 0.22f, 1f, 1f), Color.white, 8, ParticleShapeKind.SharpSpark);
                }
            }
        }

        yield return new WaitForSeconds(0.24f);
        isAttacking = false;
        SetState(State.Idle);
    }

    private IEnumerator HexBoltRoutine(Vector3 origin, Vector2 dir)
    {
        var bolt = new GameObject("CultistHexBolt");
        bolt.transform.position = origin;
        bolt.transform.localScale = Vector3.one * 0.62f;
        var bSr = bolt.AddComponent<SpriteRenderer>();
        bSr.sprite = MagicCastVfx.GetProceduralOrbSprite();
        bSr.color = new Color(0.78f, 0.24f, 1f, 1f);
        bSr.sortingOrder = 19;

        float traveled = 0f;
        float speed = 9.5f;
        while (traveled < 7.5f && bolt != null)
        {
            float step = speed * Time.deltaTime;
            traveled += step;
            bolt.transform.position += (Vector3)(dir * step);

            if (PlayerController.Instance != null &&
                Vector2.Distance(bolt.transform.position, PlayerController.Instance.transform.position) < 0.55f)
            {
                PlayerHealth.Instance?.TakeDamage(attackDamage, bolt.transform);
                MagicCastVfx.SpawnImpactRing(bolt.transform.position, 0.9f, new Color(0.78f, 0.24f, 1f, 1f), 0.2f);
                Destroy(bolt);
                yield break;
            }
            yield return null;
        }
        if (bolt != null) Destroy(bolt);
    }

    private void SetState(State s)
    {
        if (currentState == s) return;
        currentState = s;
        frameIdx = 0;
        animTimer = 0f;
    }

    private void UpdateAnimation()
    {
        if (sr == null) return;
        Sprite[] frames = currentState switch
        {
            State.Walk => walkFrames,
            State.Run => runFrames,
            State.Attack => attackFrames,
            State.Death => deathFrames,
            _ => idleFrames
        };
        if (frames == null || frames.Length == 0) return;

        animTimer += Time.deltaTime;
        float fps = currentState == State.Idle ? 6f : animFps;
        float dur = 1f / Mathf.Max(1f, fps);
        if (animTimer >= dur)
        {
            animTimer -= dur;
            if (currentState == State.Death)
                frameIdx = Mathf.Min(frameIdx + 1, frames.Length - 1);
            else
                frameIdx = (frameIdx + 1) % frames.Length;
        }
        sr.sprite = frames[frameIdx % frames.Length];
    }
}
