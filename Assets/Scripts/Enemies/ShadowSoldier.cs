using System.Collections;
using UnityEngine;

public class ShadowTemplateData
{
    public string enemyName;
    public Sprite baseSprite;
    public RuntimeAnimatorController animatorController;
    public Vector3 localScale;
    public int maxHealth;
    public float moveSpeed;
    public bool isRanged;
    public float attackRange;
    public int attackDamage;
    public float attackCooldown;
    public string sortingLayerName;
    public int sortingOrder;
}

public class ShadowSoldier : MonoBehaviour
{
    private ShadowTemplateData template;
    private int formationIndex;
    private int currentHp;
    private bool isRespawning = false;
    private float attackTimer = 0f;
    private float contactDamageTimer = 0f;
    private float auraEmitTimer = 0f;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Rigidbody2D rb;
    private CircleCollider2D bodyCollider;
    private ParticleSystem shadowFlameParticles;
    private Transform groundPoolTransform;
    private Transform currentEnemyTarget;
    private Vector2 desiredVelocity = Vector2.zero;

    private const float ReviveEnergyCost = 20f;
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    public bool IsAliveAndActive => !isRespawning && currentHp > 0;
    public int CurrentHp => currentHp;

    public void Initialize(ShadowTemplateData data, int index, Material shadowMaterial, Sprite groundPoolSprite)
    {
        template = data;
        formationIndex = index;
        currentHp = Mathf.Max(4, data.maxHealth);

        Vector3 scale = data.localScale;
        if (scale.sqrMagnitude < 0.01f) scale = Vector3.one;
        transform.localScale = scale;

        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = data.baseSprite;
        spriteRenderer.sortingLayerName = string.IsNullOrEmpty(data.sortingLayerName) ? "Default" : data.sortingLayerName;
        spriteRenderer.sortingOrder = Mathf.Max(5, data.sortingOrder);
        spriteRenderer.color = new Color(0.95f, 0.90f, 1f, 0.96f);
        if (shadowMaterial != null)
        {
            spriteRenderer.sharedMaterial = shadowMaterial;
        }
        else
        {
            Shader s = Shader.Find("Custom/SoloLevelingShadow");
            if (s != null) spriteRenderer.material = new Material(s);
        }

        if (data.animatorController != null)
        {
            animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = data.animatorController;
        }

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        bodyCollider = gameObject.AddComponent<CircleCollider2D>();
        bodyCollider.radius = 0.42f;
        bodyCollider.isTrigger = false;

        if (PlayerController.Instance != null)
        {
            foreach (var pCol in PlayerController.Instance.GetComponentsInChildren<Collider2D>(true))
            {
                if (pCol != null) Physics2D.IgnoreCollision(bodyCollider, pCol, true);
            }
        }

        if (groundPoolSprite != null)
        {
            var poolObj = new GameObject("ShadowPool");
            poolObj.transform.SetParent(transform, false);
            poolObj.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            poolObj.transform.localScale = new Vector3(0.55f, 0.34f, 1f);
            var poolSr = poolObj.AddComponent<SpriteRenderer>();
            poolSr.sprite = groundPoolSprite;
            poolSr.sortingOrder = Mathf.Max(2, spriteRenderer.sortingOrder - 2);
            poolSr.color = new Color(0.18f, 0.04f, 0.36f, 0.85f);
            groundPoolTransform = poolObj.transform;
        }

        shadowFlameParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
            "ShadowMonarchFlames",
            transform,
            ParticleShapeKind.FlameWisp,
            spriteRenderer.sortingOrder + 2
        );

        EmitAriseBurst(18);
    }

    private void Update()
    {
        if (groundPoolTransform != null)
        {
            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 5.2f + formationIndex);
            groundPoolTransform.localScale = new Vector3(0.55f * pulse, 0.34f * pulse, 1f);
        }

        auraEmitTimer -= Time.deltaTime;
        if (auraEmitTimer <= 0f)
        {
            auraEmitTimer = isRespawning ? 0.07f : 0.09f;
            EmitShadowSmokeTick(isRespawning ? 3 : 2);
        }

        if (isRespawning)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (contactDamageTimer > 0f) contactDamageTimer -= Time.deltaTime;

        CheckIncomingEnemyContactDamage();
        UpdateCombatAndMovement();
    }

    private void FixedUpdate()
    {
        if (isRespawning || rb == null) return;
        if (desiredVelocity.sqrMagnitude > 0.0001f)
        {
            rb.MovePosition(rb.position + desiredVelocity * Time.fixedDeltaTime);
        }
    }

    private void CheckIncomingEnemyContactDamage()
    {
        if (contactDamageTimer > 0f || isRespawning) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.72f);
        for (int i = 0; i < hits.Length; i++)
        {
            var eh = hits[i].GetComponentInParent<EnemyHealth>();
            if (eh != null && eh.currentHealth > 0)
            {
                contactDamageTimer = 0.78f;
                TakeShadowDamage(1);
                return;
            }
        }
    }

    private void UpdateCombatAndMovement()
    {
        currentEnemyTarget = FindNearestHostile();

        if (currentEnemyTarget != null)
        {
            Vector2 targetPos = WeaponAutoAim.GetTargetAimPoint(currentEnemyTarget);
            Vector2 delta = targetPos - (Vector2)transform.position;
            float dist = delta.magnitude;
            Vector2 dir = dist > 0.001f ? delta / dist : Vector2.right;

            if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
            {
                spriteRenderer.flipX = dir.x < 0f;
            }

            float desiredRange = template.isRanged ? Mathf.Max(3.6f, template.attackRange) : 1.35f;
            if (dist > desiredRange)
            {
                desiredVelocity = dir * Mathf.Max(template.moveSpeed, 4.4f);
            }
            else
            {
                desiredVelocity = Vector2.zero;
                if (attackTimer <= 0f)
                {
                    PerformShadowAttack(currentEnemyTarget, dir);
                }
            }
            return;
        }

        // Orbit / guard around Sung Jin-Woo (Player) when no hostiles are nearby
        if (PlayerController.Instance == null)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        float angle = (formationIndex * 52f + Time.time * 18f) * Mathf.Deg2Rad;
        Vector2 guardOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.15f + (formationIndex % 3) * 0.45f);
        Vector2 guardPoint = (Vector2)PlayerController.Instance.transform.position + guardOffset;
        Vector2 toGuard = guardPoint - (Vector2)transform.position;
        float guardDist = toGuard.magnitude;
        if (guardDist > 0.25f)
        {
            Vector2 moveDir = toGuard / guardDist;
            if (spriteRenderer != null && Mathf.Abs(moveDir.x) > 0.05f)
            {
                spriteRenderer.flipX = moveDir.x < 0f;
            }
            float stepSpeed = guardDist > 5f ? template.moveSpeed * 1.9f : template.moveSpeed;
            desiredVelocity = moveDir * Mathf.Min(stepSpeed, guardDist / Mathf.Max(0.02f, Time.deltaTime));
        }
        else
        {
            desiredVelocity = Vector2.zero;
        }
    }

    private Transform FindNearestHostile()
    {
        const float maxSearchDist = 20f;
        float bestEnemySq = maxSearchDist * maxSearchDist;
        Transform bestEnemy = null;
        Vector2 myPos = rb != null ? rb.position : (Vector2)transform.position;

        EnemyHealth[] enemies = Object.FindObjectsByType<EnemyHealth>();
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth eh = enemies[i];
            if (eh == null || !eh.gameObject.activeInHierarchy || eh.currentHealth <= 0) continue;

            Vector2 aimPt = WeaponAutoAim.GetTargetAimPoint(eh.transform);
            float sq = (aimPt - myPos).sqrMagnitude;
            if (sq < bestEnemySq)
            {
                bestEnemySq = sq;
                bestEnemy = eh.transform;
            }
        }
        if (bestEnemy != null) return bestEnemy;

        float bestDummySq = maxSearchDist * maxSearchDist;
        Transform bestDummy = null;
        DummyTarget[] dummies = Object.FindObjectsByType<DummyTarget>();
        for (int i = 0; i < dummies.Length; i++)
        {
            DummyTarget d = dummies[i];
            if (d == null || !d.gameObject.activeInHierarchy) continue;

            Vector2 aimPt = WeaponAutoAim.GetTargetAimPoint(d.transform);
            float sq = (aimPt - myPos).sqrMagnitude;
            if (sq < bestDummySq)
            {
                bestDummySq = sq;
                bestDummy = d.transform;
            }
        }
        return bestDummy;
    }

    private void PerformShadowAttack(Transform target, Vector2 dir)
    {
        attackTimer = template.attackCooldown;
        if (animator != null)
        {
            for (int i = 0; i < animator.parameterCount; i++)
            {
                if (animator.GetParameter(i).nameHash == AttackHash)
                {
                    animator.SetTrigger(AttackHash);
                    break;
                }
            }
        }

        if (template.isRanged)
        {
            SpawnShadowBolt(dir);
            return;
        }

        // Melee Shadow Strike lunge + burst
        if (rb != null) rb.MovePosition(rb.position + dir * 0.22f);
        else transform.position += (Vector3)(dir * 0.22f);
        EmitAriseBurst(8);

        var eh = target.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            eh.TakeDamage(template.attackDamage);
            return;
        }

        var dummy = target.GetComponent<DummyTarget>();
        if (dummy != null)
        {
            dummy.TakeDamage(template.attackDamage);
        }
    }

    private void SpawnShadowBolt(Vector2 dir)
    {
        var boltObj = new GameObject("ShadowBoltVFX");
        boltObj.transform.position = transform.position + (Vector3)(dir * 0.35f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        boltObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        var sr = boltObj.AddComponent<SpriteRenderer>();
        sr.sprite = ShadowArmyManager.Instance != null ? ShadowArmyManager.Instance.ShadowBoltSprite : null;
        if (sr.sprite == null)
        {
            sr.sprite = spriteRenderer != null ? spriteRenderer.sprite : null;
            boltObj.transform.localScale = Vector3.one * 0.38f;
        }
        else
        {
            boltObj.transform.localScale = Vector3.one * 0.9f;
        }
        sr.sortingOrder = 16;
        sr.color = new Color(0.65f, 0.30f, 1f, 0.96f);

        var col = boltObj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.28f;

        var proj = boltObj.AddComponent<ShadowBoltProjectile>();
        proj.Launch(dir, template.attackDamage, 13.5f, 9f);
    }

    public void TakeShadowDamage(int damage)
    {
        if (isRespawning || damage <= 0) return;
        currentHp -= damage;
        StartCoroutine(DamageFlashRoutine());
        if (currentHp <= 0)
        {
            currentHp = 0;
            StartCoroutine(DeathOrInfiniteResurrectRoutine());
        }
    }

    private IEnumerator DamageFlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(0.75f, 0.85f, 1f, 0.55f);
        yield return new WaitForSeconds(0.10f);
        if (spriteRenderer != null && !isRespawning)
        {
            spriteRenderer.color = new Color(0.95f, 0.90f, 1f, 0.96f);
        }
    }

    private IEnumerator DeathOrInfiniteResurrectRoutine()
    {
        isRespawning = true;
        if (bodyCollider != null) bodyCollider.enabled = false;
        EmitAriseBurst(14);

        // Check Solo Leveling Monarch Energy pool: Shadows resurrect infinitely while Energy > 0
        bool canResurrect = PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy > 0.01f;
        if (!canResurrect)
        {
            float fade = 0f;
            while (fade < 0.45f)
            {
                fade += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = new Color(0.45f, 0.12f, 0.9f, 1f - fade / 0.45f);
                }
                yield return null;
            }
            ShadowArmyManager.Instance?.UnregisterShadow(this);
            Destroy(gameObject);
            yield break;
        }

        // Dissolve briefly into dark shadow mist, then ARISE! infinitely using Ultimate Energy
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        yield return new WaitForSeconds(0.75f);

        float stillHasEnergy = PlayerEnergy.Instance != null ? PlayerEnergy.Instance.CurrentEnergy : 0f;
        if (stillHasEnergy <= 0.01f)
        {
            ShadowArmyManager.Instance?.UnregisterShadow(this);
            Destroy(gameObject);
            yield break;
        }

        float spend = Mathf.Min(stillHasEnergy, ReviveEnergyCost);
        PlayerEnergy.Instance.TryConsumeEnergy(spend);

        currentHp = Mathf.Max(4, template.maxHealth);
        isRespawning = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = new Color(0.95f, 0.90f, 1f, 0.96f);
        }
        if (bodyCollider != null) bodyCollider.enabled = true;

        ShadowArmyManager.Instance?.SpawnArisePillarAt(transform.position);
        EmitAriseBurst(22);
    }

    public void RestoreToFullVigor()
    {
        if (isRespawning) return;
        currentHp = Mathf.Max(currentHp, template.maxHealth);
        EmitAriseBurst(10);
    }

    public void EmitAriseBurst(int count)
    {
        if (shadowFlameParticles == null) return;
        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            float speed = Random.Range(1.0f, 3.2f);
            ep.position = transform.position + new Vector3(Mathf.Cos(ang) * 0.25f, Random.Range(-0.2f, 0.35f), 0f);
            ep.velocity = new Vector3(Mathf.Cos(ang) * speed * 0.55f, Mathf.Abs(Mathf.Sin(ang)) * speed + 1.2f, 0f);
            ep.startSize = Random.Range(0.26f, 0.52f);
            ep.startLifetime = Random.Range(0.35f, 0.65f);
            ep.startColor = PickSoloLevelingFlameColor(i);
            shadowFlameParticles.Emit(ep, 1);
        }
    }

    private void EmitShadowSmokeTick(int count)
    {
        if (shadowFlameParticles == null) return;
        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = transform.position + new Vector3(Random.Range(-0.34f, 0.34f), Random.Range(-0.28f, 0.22f), 0f);
            ep.velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.85f, 2.1f), 0f);
            ep.startSize = Random.Range(0.20f, 0.40f);
            ep.startLifetime = Random.Range(0.35f, 0.65f);
            ep.startColor = PickSoloLevelingFlameColor(Random.Range(0, 6));
            shadowFlameParticles.Emit(ep, 1);
        }
    }

    private static Color PickSoloLevelingFlameColor(int seed)
    {
        return (seed % 3) switch
        {
            0 => new Color(0.06f, 0.02f, 0.14f, 0.96f), // Deep abyssal obsidian shadow
            1 => new Color(0.56f, 0.18f, 1.00f, 0.94f), // Solo Leveling electric violet
            _ => new Color(0.18f, 0.62f, 1.00f, 0.92f)  // Shadow Monarch cyan-blue flame
        };
    }

    private void OnDestroy()
    {
        ShadowArmyManager.Instance?.UnregisterShadow(this);
    }
}

public class ShadowBoltProjectile : MonoBehaviour
{
    private Vector2 moveDir;
    private int damage;
    private float speed;
    private float maxDistance;
    private float traveled;

    public void Launch(Vector2 dir, int dmg, float moveSpeed, float range)
    {
        moveDir = dir.normalized;
        damage = Mathf.Max(1, dmg);
        speed = moveSpeed;
        maxDistance = range;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(moveDir * step);
        traveled += step;
        if (traveled >= maxDistance)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.isTrigger) return;
        if (PlayerController.Instance != null && other.transform.IsChildOf(PlayerController.Instance.transform)) return;
        if (other.GetComponent<ShadowSoldier>() != null) return;

        var eh = other.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            eh.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        var dummy = other.GetComponent<DummyTarget>();
        if (dummy != null)
        {
            dummy.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (other.GetComponent<Indestructible>() != null)
        {
            Destroy(gameObject);
        }
    }
}
