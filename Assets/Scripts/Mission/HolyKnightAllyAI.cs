using UnityEngine;

/// <summary>
/// Enables a HolyKnightNPC (Commander Garrick) to fight alongside Vael as an AI Ally
/// during the Stage 3 Bridge Standoff.
/// </summary>
[RequireComponent(typeof(HolyKnightNPC))]
public class HolyKnightAllyAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3.6f;
    [SerializeField] private float attackRange = 1.45f;
    [SerializeField] private float attackCooldown = 0.85f;
    [SerializeField] private int attackDamage = 18;
    [SerializeField] private float aggroRadius = 11f;

    private HolyKnightNPC knight;
    private bool combatActive = false;
    private float attackTimer = 0f;
    private Vector3 guardAnchor;

    private void Awake()
    {
        knight = GetComponent<HolyKnightNPC>();
    }

    public void SetCombatActive(bool active, Vector3 anchorPosition)
    {
        combatActive = active;
        guardAnchor = anchorPosition;
        attackTimer = 0f;
        if (!active && knight != null)
        {
            knight.SetState(HolyKnightNPC.KnightState.Idle);
        }
    }

    private void Update()
    {
        if (!combatActive || knight == null) return;
        if (VaelDialogueRunner.IsDialogueOpen) return;

        attackTimer -= Time.deltaTime;
        EnemyHealth target = FindNearestEnemy();

        if (target == null)
        {
            float distHome = Vector2.Distance(transform.position, guardAnchor);
            if (distHome > 0.45f)
            {
                knight.SetState(HolyKnightNPC.KnightState.Walk);
                Vector3 next = Vector3.MoveTowards(transform.position, guardAnchor, moveSpeed * 0.7f * Time.deltaTime);
                knight.SetFacing(next.x < transform.position.x);
                transform.position = next;
            }
            else
            {
                knight.SetState(HolyKnightNPC.KnightState.Idle);
            }
            return;
        }

        Vector3 delta = target.transform.position - transform.position;
        float dist = delta.magnitude;
        if (Mathf.Abs(delta.x) > 0.05f) knight.SetFacing(delta.x < 0f);

        if (dist > attackRange)
        {
            knight.SetState(HolyKnightNPC.KnightState.Run);
            transform.position = Vector3.MoveTowards(transform.position, target.transform.position, moveSpeed * Time.deltaTime);
        }
        else
        {
            knight.SetState(HolyKnightNPC.KnightState.Attack);
            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                target.TakeDamage(attackDamage);
                MagicCastVfx.SpawnImpactBurst(target.transform.position, new Color(1f, 0.90f, 0.50f, 1f), Color.white, 8, ParticleShapeKind.SharpSpark);
            }
        }
    }

    private EnemyHealth FindNearestEnemy()
    {
        EnemyHealth best = null;
        float bestDist = aggroRadius;
        foreach (var e in FindObjectsByType<EnemyHealth>())
        {
            if (e == null || e.currentHealth <= 0) continue;
            if (e.GetComponent<ObsidianTotemTarget>() != null) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = e;
            }
        }
        return best;
    }
}
