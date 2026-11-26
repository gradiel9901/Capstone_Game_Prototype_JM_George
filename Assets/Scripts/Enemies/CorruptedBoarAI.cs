using System.Collections.Generic;
using UnityEngine;

public class CorruptedBoarAI : MonoBehaviour
{
    public static readonly List<CorruptedBoarAI> ActiveBoars = new List<CorruptedBoarAI>();
    public static bool AllAggroPlayer { get; private set; }

    private static readonly List<Transform> BreakableStructures = new List<Transform>();
    private static bool structuresCachedForScene = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        AllAggroPlayer = false;
        structuresCachedForScene = false;
        BreakableStructures.Clear();
    }

    public static void AlertAllBoarsToPlayer()
    {
        if (AllAggroPlayer) return;
        AllAggroPlayer = true;
        foreach (var boar in ActiveBoars)
        {
            if (boar != null)
            {
                boar.lockedVillager = null;
            }
        }
    }

    private enum BoarState { Idle, Walk, Run, Attack }

    [Header("Movement & Combat")]
    [SerializeField] private float walkSpeed = 1.9f;
    [SerializeField] private float runSpeed = 3.65f;
    [SerializeField] private float steeringSmoothing = 9f;
    [SerializeField] private float attackRange = 1.15f;
    [SerializeField] private float attackDuration = 0.42f;
    [SerializeField] private float attackCooldown = 0.65f;
    [SerializeField] private float structureBreakRadius = 1.45f;
    [SerializeField] private int playerDamage = 1;
    [SerializeField] private Vector2 boundsMin = new Vector2(-10.5f, -5.8f);
    [SerializeField] private Vector2 boundsMax = new Vector2(11.8f, 5.2f);

    [Header("Animations (Idle / Walk / Run / Attack)")]
    [SerializeField] private Sprite[] idleDown;
    [SerializeField] private Sprite[] idleUp;
    [SerializeField] private Sprite[] idleSide;

    [SerializeField] private Sprite[] walkDown;
    [SerializeField] private Sprite[] walkUp;
    [SerializeField] private Sprite[] walkSide;

    [SerializeField] private Sprite[] runDown;
    [SerializeField] private Sprite[] runUp;
    [SerializeField] private Sprite[] runSide;

    [SerializeField] private Sprite[] attackDown;
    [SerializeField] private Sprite[] attackUp;
    [SerializeField] private Sprite[] attackSide;

    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private Knockback knockback;
    private BoarState state = BoarState.Idle;
    private Vector2 desiredVelocity = Vector2.zero;
    private Vector2 currentVelocity = Vector2.zero;
    private Vector2 animDir = Vector2.left;
    private float dirSwitchLock;
    private float stuckTimer;
    private Vector2 lastFixedPos;
    private float sidestepSign = 1f;
    private Vector2 patrolTarget;
    private float stateTimer;
    private float attackCooldownTimer;
    private float animTimer;
    private int frameIdx;
    private bool didDealAttackHit;
    private RunningVillagerNPC lockedVillager;

    private void OnEnable()
    {
        if (!ActiveBoars.Contains(this)) ActiveBoars.Add(this);
    }

    private void OnDisable()
    {
        ActiveBoars.Remove(this);
    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            lastFixedPos = rb.position;
        }
        sidestepSign = (Random.value > 0.5f) ? 1f : -1f;
        knockback = GetComponent<Knockback>();
        AllAggroPlayer = false;
        CacheBreakableStructures();
        PickPatrolTarget();
    }

    private void OnDestroy()
    {
        if (ActiveBoars.Count == 0)
        {
            structuresCachedForScene = false;
            BreakableStructures.Clear();
            AllAggroPlayer = false;
        }
    }

    private static void CacheBreakableStructures()
    {
        if (structuresCachedForScene) return;
        structuresCachedForScene = true;
        BreakableStructures.Clear();

        var propsRoot = GameObject.Find("DestroyedTownProps");
        if (propsRoot == null) propsRoot = GameObject.Find("TownProps");
        if (propsRoot == null) return;

        for (int i = 0; i < propsRoot.transform.childCount; i++)
        {
            var c = propsRoot.transform.GetChild(i);
            string n = c.name;
            // Keep big buildings/houses, forest/trees, dead NPCs, torches, and atmosphere emitters intact
            if (n.StartsWith("DestroyedHouse_") ||
                n.StartsWith("TownProp_Watchtower") ||
                n.IndexOf("Tree", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Forest", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Torche", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.StartsWith("DeadNPC_") ||
                n.StartsWith("RuinsFire_") ||
                n.StartsWith("TownDriftingAsh"))
            {
                continue;
            }
            BreakableStructures.Add(c);
        }
    }

    private void Update()
    {
        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= Time.deltaTime;
        if (dirSwitchLock > 0f)
            dirSwitchLock -= Time.deltaTime;

        if (knockback != null && knockback.GettingKnockedBack)
        {
            desiredVelocity = Vector2.zero;
            UpdateAnimation();
            return;
        }

        if (state == BoarState.Attack)
        {
            desiredVelocity = Vector2.zero;
            stateTimer -= Time.deltaTime;
            if (!didDealAttackHit && stateTimer <= attackDuration * 0.55f)
            {
                didDealAttackHit = true;
                ExecuteAttackHit();
            }
            if (stateTimer <= 0f)
            {
                state = BoarState.Idle;
                stateTimer = 0.2f;
                attackCooldownTimer = attackCooldown;
            }
            UpdateAnimation();
            return;
        }

        if (state == BoarState.Run || state == BoarState.Attack)
        {
            BreakNearbyStructures();
        }

        // Priority 1: If player attacked any boar, ALL boars abandon villagers and attack the player!
        if (AllAggroPlayer && PlayerController.Instance != null)
        {
            Vector2 toPlayer = (Vector2)PlayerController.Instance.transform.position - (Vector2)transform.position;
            float pDist = toPlayer.magnitude;
            Vector2 dir = pDist > 0.01f ? toPlayer / pDist : animDir;

            if (pDist <= attackRange && attackCooldownTimer <= 0f)
            {
                UpdateAnimDir(dir, true);
                StartAttack();
            }
            else
            {
                state = BoarState.Run;
                desiredVelocity = dir * runSpeed;
                UpdateAnimDir(dir, false);
            }
            UpdateAnimation();
            return;
        }

        // Priority 2: Lock onto ONE villager and chase until dead (kill them one by one!)
        if (lockedVillager == null || lockedVillager.IsDead)
        {
            lockedVillager = FindNearestAvailableVillager();
        }

        if (lockedVillager != null)
        {
            Vector2 toTarget = (Vector2)lockedVillager.transform.position - (Vector2)transform.position;
            float dist = toTarget.magnitude;
            Vector2 dir = dist > 0.01f ? toTarget / dist : animDir;

            if (dist <= attackRange && attackCooldownTimer <= 0f)
            {
                UpdateAnimDir(dir, true);
                StartAttack();
            }
            else
            {
                state = BoarState.Run;
                desiredVelocity = dir * runSpeed;
                UpdateAnimDir(dir, false);
            }
            UpdateAnimation();
            return;
        }

        // Priority 3: Once all villagers are dead, chase Player
        if (PlayerController.Instance != null)
        {
            Vector2 toPlayer = (Vector2)PlayerController.Instance.transform.position - (Vector2)transform.position;
            float pDist = toPlayer.magnitude;
            Vector2 dir = pDist > 0.01f ? toPlayer / pDist : animDir;
            if (pDist <= attackRange && attackCooldownTimer <= 0f)
            {
                UpdateAnimDir(dir, true);
                StartAttack();
            }
            else
            {
                state = BoarState.Run;
                desiredVelocity = dir * (runSpeed * 0.9f);
                UpdateAnimDir(dir, false);
            }
            UpdateAnimation();
            return;
        }

        // Priority 3: Smooth Patrol Walk / Idle
        stateTimer -= Time.deltaTime;
        if (state == BoarState.Idle)
        {
            desiredVelocity = Vector2.zero;
            if (stateTimer <= 0f)
            {
                PickPatrolTarget();
                state = BoarState.Walk;
                stateTimer = Random.Range(2.2f, 4.0f);
            }
        }
        else
        {
            Vector2 delta = patrolTarget - (Vector2)transform.position;
            if (delta.magnitude < 0.45f || stateTimer <= 0f)
            {
                state = BoarState.Idle;
                desiredVelocity = Vector2.zero;
                stateTimer = Random.Range(0.8f, 1.6f);
            }
            else
            {
                Vector2 dir = delta.normalized;
                desiredVelocity = dir * walkSpeed;
                UpdateAnimDir(dir, false);
            }
        }

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (knockback != null && knockback.GettingKnockedBack) return;

        Vector2 steeredDesired = SteerAroundObstacles(desiredVelocity);
        currentVelocity = Vector2.Lerp(currentVelocity, steeredDesired, 1f - Mathf.Exp(-steeringSmoothing * Time.fixedDeltaTime));
        if (currentVelocity.sqrMagnitude < 0.0004f)
        {
            stuckTimer = 0f;
            lastFixedPos = rb.position;
            return;
        }

        // Detect if stuck against an unbreakable wall/house and flip sidestep direction
        float moved = Vector2.Distance(rb.position, lastFixedPos);
        if (desiredVelocity.sqrMagnitude > 0.1f && moved < 0.008f)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer > 0.35f)
            {
                sidestepSign = -sidestepSign;
                stuckTimer = 0f;
            }
        }
        else
        {
            stuckTimer = 0f;
        }
        lastFixedPos = rb.position;

        Vector2 next = rb.position + currentVelocity * Time.fixedDeltaTime;
        next.x = Mathf.Clamp(next.x, boundsMin.x, boundsMax.x);
        next.y = Mathf.Clamp(next.y, boundsMin.y, boundsMax.y);
        rb.MovePosition(next);
    }

    private Vector2 SteerAroundObstacles(Vector2 vel)
    {
        float speed = vel.magnitude;
        if (speed < 0.05f) return vel;

        Vector2 dir = vel / speed;
        Vector2 origin = rb != null ? rb.position + new Vector2(0f, 0.35f) : (Vector2)transform.position;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.38f, dir, 0.95f);
        bool blocked = false;
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform == transform) continue;
            if (h.collider.GetComponent<PlayerController>() != null) continue;
            if (IsBreakableStructure(h.collider.transform))
            {
                // Smash breakable obstacle immediately on approach instead of getting stuck
                TryBreakStructure(h.collider.transform);
                continue;
            }
            blocked = true;
            break;
        }

        if (!blocked) return vel;

        // Slide cleanly around unbreakable buildings/trees
        Vector2 perp = new Vector2(-dir.y, dir.x) * sidestepSign;
        Vector2 slideDir = (dir * 0.35f + perp * 0.95f).normalized;
        return slideDir * speed;
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (col != null && col.collider != null)
            TryBreakStructure(col.collider.transform);
    }

    private void OnCollisionStay2D(Collision2D col)
    {
        if (col != null && col.collider != null)
            TryBreakStructure(col.collider.transform);
    }

    private void UpdateAnimDir(Vector2 dir, bool force)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        if (!force && dirSwitchLock > 0f) return;

        Vector2 dn = dir.normalized;
        bool wantSide = Mathf.Abs(dn.x) > Mathf.Abs(dn.y) + 0.14f;
        bool wasSide = Mathf.Abs(animDir.x) >= Mathf.Abs(animDir.y);

        Vector2 nextCard = wantSide
            ? (dn.x >= 0f ? Vector2.right : Vector2.left)
            : (dn.y >= 0f ? Vector2.up : Vector2.down);

        if (!wantSide && wasSide && Mathf.Abs(dn.y) <= Mathf.Abs(dn.x) + 0.14f)
            nextCard = animDir;

        if (nextCard != animDir)
        {
            animDir = nextCard;
            dirSwitchLock = 0.22f;
        }
    }

    private void StartAttack()
    {
        state = BoarState.Attack;
        desiredVelocity = Vector2.zero;
        currentVelocity = Vector2.zero;
        stateTimer = attackDuration;
        didDealAttackHit = false;
        frameIdx = 0;
        animTimer = 0f;
    }

    private void ExecuteAttackHit()
    {
        if (!AllAggroPlayer && lockedVillager != null && !lockedVillager.IsDead)
        {
            float dist = Vector2.Distance(transform.position, lockedVillager.transform.position);
            if (dist <= attackRange * 1.55f)
            {
                lockedVillager.Die(animDir);
                lockedVillager = null;
                return;
            }
        }

        if (PlayerController.Instance != null && PlayerHealth.Instance != null)
        {
            float pDist = Vector2.Distance(transform.position, PlayerController.Instance.transform.position);
            if (pDist <= attackRange * 1.35f)
            {
                PlayerHealth.Instance.TakeDamage(playerDamage, transform);
            }
        }
    }

    private void BreakNearbyStructures()
    {
        Vector2 myPos = transform.position;
        float radSq = structureBreakRadius * structureBreakRadius;

        for (int i = BreakableStructures.Count - 1; i >= 0; i--)
        {
            Transform t = BreakableStructures[i];
            if (t == null)
            {
                BreakableStructures.RemoveAt(i);
                continue;
            }

            bool shouldBreak = ((Vector2)t.position - myPos).sqrMagnitude <= radSq;
            if (!shouldBreak)
            {
                var col = t.GetComponent<Collider2D>();
                if (col != null)
                {
                    Vector2 closest = col.ClosestPoint(myPos);
                    if ((closest - myPos).sqrMagnitude <= 0.75f * 0.75f)
                        shouldBreak = true;
                }
            }

            if (shouldBreak)
            {
                SpawnStructureDebris(t.position);
                BreakableStructures.RemoveAt(i);
                Destroy(t.gameObject);
            }
        }
    }

    private static bool IsBreakableStructure(Transform t)
    {
        for (int i = 0; i < BreakableStructures.Count; i++)
        {
            if (BreakableStructures[i] == t) return true;
        }
        return false;
    }

    private static void TryBreakStructure(Transform t)
    {
        if (t == null) return;
        for (int i = BreakableStructures.Count - 1; i >= 0; i--)
        {
            if (BreakableStructures[i] == t)
            {
                SpawnStructureDebris(t.position);
                BreakableStructures.RemoveAt(i);
                Destroy(t.gameObject);
                return;
            }
        }
    }

    private static void SpawnStructureDebris(Vector3 pos)
    {
        var fxGo = new GameObject("StructureDebrisBurst");
        fxGo.transform.position = pos;
        var ps = fxGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.60f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.64f, 0.42f, 0.24f, 1f),
            new Color(0.45f, 0.44f, 0.48f, 1f)
        );
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.35f;
        var psr = fxGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 7;
        var defSh = Shader.Find("Sprites/Default");
        if (defSh != null) psr.material = new Material(defSh);
        ps.Play();
        Destroy(fxGo, 1.2f);
    }

    private RunningVillagerNPC FindNearestAvailableVillager()
    {
        RunningVillagerNPC bestUnclaimed = null;
        float bestUnclaimedDistSq = float.MaxValue;
        RunningVillagerNPC bestAny = null;
        float bestAnyDistSq = float.MaxValue;

        Vector2 myPos = transform.position;
        foreach (var v in FindObjectsByType<RunningVillagerNPC>())
        {
            if (v == null || v.IsDead) continue;
            float dSq = ((Vector2)v.transform.position - myPos).sqrMagnitude;

            if (dSq < bestAnyDistSq)
            {
                bestAnyDistSq = dSq;
                bestAny = v;
            }

            bool claimed = false;
            foreach (var other in ActiveBoars)
            {
                if (other != null && other != this && other.lockedVillager == v)
                {
                    claimed = true;
                    break;
                }
            }
            if (!claimed && dSq < bestUnclaimedDistSq)
            {
                bestUnclaimedDistSq = dSq;
                bestUnclaimed = v;
            }
        }

        return bestUnclaimed != null ? bestUnclaimed : bestAny;
    }

    private void PickPatrolTarget()
    {
        patrolTarget = new Vector2(
            Random.Range(boundsMin.x + 1.2f, boundsMax.x - 1.2f),
            Random.Range(boundsMin.y + 1.2f, boundsMax.y - 1.2f)
        );
    }

    private void UpdateAnimation()
    {
        if (sr == null) return;

        Sprite[] frames;
        float fps;
        bool useSide = Mathf.Abs(animDir.x) >= Mathf.Abs(animDir.y);
        bool up = !useSide && animDir.y > 0f;

        switch (state)
        {
            case BoarState.Attack:
                frames = useSide ? attackSide : (up ? attackUp : attackDown);
                fps = 8f;
                break;
            case BoarState.Run:
                frames = useSide ? runSide : (up ? runUp : runDown);
                fps = 9f;
                break;
            case BoarState.Walk:
                frames = useSide ? walkSide : (up ? walkUp : walkDown);
                fps = 6f;
                break;
            default:
                frames = useSide ? idleSide : (up ? idleUp : idleDown);
                fps = 4f;
                break;
        }

        // Side sprites face LEFT in the atlas; flipX when facing RIGHT
        sr.flipX = useSide && animDir.x > 0.05f;

        if (frames != null && frames.Length > 0)
        {
            animTimer += Time.deltaTime;
            float dur = 1f / Mathf.Max(1f, fps);
            if (animTimer >= dur)
            {
                animTimer -= dur;
                frameIdx = (frameIdx + 1) % frames.Length;
            }
            sr.sprite = frames[frameIdx % frames.Length];
        }
    }
}
