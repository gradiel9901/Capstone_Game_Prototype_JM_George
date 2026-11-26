using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MagicFlightMode
{
    HomingCurve = 0,
    SineHelix = 1,
    OrbitThenLaunch = 2,
    PincerConverge = 3,
    GravityVortex = 4
}

/// <summary>
/// Distinct magical projectile controller for Basic, Epic, and Legendary Staves.
/// Supports homing arcs, double-helix spirals, orbiting stars that lock-on and launch,
/// pincer-converging shadow fangs, and slow-moving gravity wells that pull enemies inward.
/// </summary>
public class MagicSpellProjectile : MonoBehaviour
{
    private MagicFlightMode flightMode = MagicFlightMode.HomingCurve;
    private Vector2 baseDir = Vector2.right;
    private Vector2 currentDir = Vector2.right;
    private Vector3 startPos;
    private Transform target;
    private Transform orbitAnchor;

    private float moveSpeed = 14f;
    private float maxRange = 10f;
    private float maxLifetime = 2.4f;
    private float elapsed = 0f;
    private int damage = 10;
    private bool isPiercing = false;

    // Curve / Helix / Orbit / Pincer params
    private float curveSign = 1f;
    private float curveStrength = 0f;
    private float homingTurnRate = 240f;
    private float helixAmplitude = 0.55f;
    private float helixFrequency = 13f;
    private float orbitDuration = 0.18f;
    private float orbitRadius = 0.85f;
    private float orbitStartAngle = 0f;
    private float orbitAngularSpeed = 480f;
    private float spinSpeed = 360f;

    // Gravity vortex params
    private float vortexRadius = 2.8f;
    private float vortexPullForce = 5.5f;
    private float vortexTickInterval = 0.22f;
    private float vortexTickTimer = 0f;
    private float aoeOnImpactRadius = 0f;

    // Visuals
    private Color primaryColor = Color.cyan;
    private Color secondaryColor = Color.white;
    private ParticleShapeKind trailShape = ParticleShapeKind.SoftGlowOrb;
    private ParticleSystem trailPs;
    private float trailTimer = 0f;
    private SpriteRenderer sr;
    private Vector3 baseScale = Vector3.one;

    private readonly HashSet<Collider2D> hitColliders = new HashSet<Collider2D>();
    private bool launchedFromOrbit = false;
    private bool hasDetonated = false;

    public static MagicSpellProjectile Spawn(
        Sprite sprite,
        Vector3 position,
        Vector2 direction,
        MagicFlightMode mode,
        int damage,
        float speed,
        float range,
        float scale,
        Color primaryColor,
        Color secondaryColor,
        bool piercing = false,
        Transform homingTarget = null,
        Transform orbitOwner = null,
        float curveSign = 1f,
        float curveStrength = 0.4f,
        float orbitStartAngleDeg = 0f,
        float orbitDelay = 0.18f,
        float aoeImpactRadius = 0f,
        ParticleShapeKind trailShape = ParticleShapeKind.SoftGlowOrb)
    {
        var go = new GameObject($"MagicSpell_{mode}");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : MagicCastVfx.GetProceduralOrbSprite();
        sr.color = primaryColor;
        sr.sortingOrder = 19;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = mode == MagicFlightMode.GravityVortex ? 0.55f : 0.34f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        // Add crisp additive-feel trail renderer
        var tr = go.AddComponent<TrailRenderer>();
        tr.time = mode == MagicFlightMode.GravityVortex ? 0.32f : 0.20f;
        tr.startWidth = 0.28f * scale;
        tr.endWidth = 0.02f;
        tr.sortingOrder = 18;
        tr.material = new Material(Shader.Find("Sprites/Default"));
        tr.startColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.85f);
        tr.endColor = new Color(secondaryColor.r, secondaryColor.g, secondaryColor.b, 0f);

        var proj = go.AddComponent<MagicSpellProjectile>();
        proj.sr = sr;
        proj.baseScale = Vector3.one * scale;
        proj.flightMode = mode;
        proj.baseDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        proj.currentDir = proj.baseDir;
        proj.startPos = position;
        proj.target = homingTarget;
        proj.orbitAnchor = orbitOwner;
        proj.damage = Mathf.Max(1, damage);
        proj.moveSpeed = speed;
        proj.maxRange = range;
        proj.isPiercing = piercing;
        proj.primaryColor = primaryColor;
        proj.secondaryColor = secondaryColor;
        proj.curveSign = curveSign >= 0f ? 1f : -1f;
        proj.curveStrength = curveStrength;
        proj.orbitStartAngle = orbitStartAngleDeg * Mathf.Deg2Rad;
        proj.orbitDuration = orbitDelay;
        proj.aoeOnImpactRadius = aoeImpactRadius;
        proj.trailShape = trailShape;
        proj.maxLifetime = mode == MagicFlightMode.GravityVortex ? 1.55f : Mathf.Clamp(range / Mathf.Max(2f, speed) + 0.7f, 0.8f, 3.0f);

        if (mode == MagicFlightMode.HomingCurve && Mathf.Abs(curveStrength) > 0.01f)
        {
            // Kick off at a slight curve angle so the homing arc is visibly sweeping
            float kickDeg = proj.curveSign * Mathf.Clamp(curveStrength * 42f, 10f, 45f);
            proj.currentDir = RotateVec(proj.baseDir, kickDeg);
        }
        else if (mode == MagicFlightMode.PincerConverge)
        {
            float pincerDeg = proj.curveSign * 52f;
            proj.currentDir = RotateVec(proj.baseDir, pincerDeg);
        }

        proj.OrientToDirection(proj.currentDir);
        return proj;
    }

    private void Update()
    {
        if (hasDetonated) return;
        float dt = Time.deltaTime;
        elapsed += dt;

        if (elapsed >= maxLifetime)
        {
            DetonateAndDestroy();
            return;
        }

        switch (flightMode)
        {
            case MagicFlightMode.HomingCurve:
                UpdateHomingCurve(dt);
                break;
            case MagicFlightMode.SineHelix:
                UpdateSineHelix(dt);
                break;
            case MagicFlightMode.OrbitThenLaunch:
                UpdateOrbitThenLaunch(dt);
                break;
            case MagicFlightMode.PincerConverge:
                UpdatePincerConverge(dt);
                break;
            case MagicFlightMode.GravityVortex:
                UpdateGravityVortex(dt);
                break;
        }

        EmitTrailParticles(dt);

        if (flightMode != MagicFlightMode.OrbitThenLaunch || launchedFromOrbit)
        {
            if (Vector3.Distance(startPos, transform.position) > maxRange)
            {
                DetonateAndDestroy();
            }
        }
    }

    private void UpdateHomingCurve(float dt)
    {
        Vector2 desired = baseDir;
        if (WeaponAutoAim.IsValidTarget(target))
        {
            Vector2 toTarget = WeaponAutoAim.GetTargetAimPoint(target) - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.04f) desired = toTarget.normalized;
        }

        float maxStep = homingTurnRate * dt * Mathf.Deg2Rad;
        float curAng = Mathf.Atan2(currentDir.y, currentDir.x);
        float desAng = Mathf.Atan2(desired.y, desired.x);
        float newAng = Mathf.MoveTowardsAngle(curAng * Mathf.Rad2Deg, desAng * Mathf.Rad2Deg, maxStep * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        currentDir = new Vector2(Mathf.Cos(newAng), Mathf.Sin(newAng));

        transform.position += (Vector3)(currentDir * (moveSpeed * dt));
        OrientToDirection(currentDir);
        float pulse = 1f + 0.12f * Mathf.Sin(elapsed * 22f);
        transform.localScale = baseScale * pulse;
    }

    private void UpdateSineHelix(float dt)
    {
        float forwardDist = elapsed * moveSpeed;
        Vector2 perp = new Vector2(-baseDir.y, baseDir.x);
        float wave = Mathf.Sin(elapsed * helixFrequency) * helixAmplitude * curveSign;
        Vector3 nextPos = startPos + (Vector3)(baseDir * forwardDist + perp * wave);
        Vector2 vel = (nextPos - transform.position);
        transform.position = nextPos;
        if (vel.sqrMagnitude > 0.00001f) OrientToDirection(vel.normalized);
    }

    private void UpdateOrbitThenLaunch(float dt)
    {
        if (!launchedFromOrbit)
        {
            if (elapsed < orbitDuration && orbitAnchor != null)
            {
                float ang = orbitStartAngle + elapsed * orbitAngularSpeed * Mathf.Deg2Rad * curveSign;
                Vector3 center = orbitAnchor.position + new Vector3(0f, 0.55f, 0f);
                float r = Mathf.Lerp(0.35f, orbitRadius, Mathf.Clamp01(elapsed / Mathf.Max(0.05f, orbitDuration)));
                transform.position = center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.72f, 0f);
                transform.Rotate(0f, 0f, spinSpeed * dt);
                return;
            }

            launchedFromOrbit = true;
            startPos = transform.position;
            if (WeaponAutoAim.IsValidTarget(target))
            {
                Vector2 toT = WeaponAutoAim.GetTargetAimPoint(target) - (Vector2)transform.position;
                if (toT.sqrMagnitude > 0.04f)
                {
                    baseDir = toT.normalized;
                    currentDir = RotateVec(baseDir, curveSign * 18f);
                }
            }
            MagicCastVfx.SpawnImpactRing(transform.position, 0.55f, primaryColor, 0.16f);
        }

        UpdateHomingCurve(dt);
    }

    private void UpdatePincerConverge(float dt)
    {
        // First 30% arcs outward, then aggressively snaps inward toward target / aim line
        Vector2 desired = baseDir;
        if (WeaponAutoAim.IsValidTarget(target))
        {
            Vector2 toTarget = WeaponAutoAim.GetTargetAimPoint(target) - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.04f) desired = toTarget.normalized;
        }
        else
        {
            Vector2 aimPoint = (Vector2)startPos + baseDir * (maxRange * 0.65f);
            Vector2 toAim = aimPoint - (Vector2)transform.position;
            if (toAim.sqrMagnitude > 0.2f) desired = toAim.normalized;
        }

        float turnSpeed = elapsed < 0.12f ? 110f : 420f;
        float curAng = Mathf.Atan2(currentDir.y, currentDir.x) * Mathf.Rad2Deg;
        float desAng = Mathf.Atan2(desired.y, desired.x) * Mathf.Rad2Deg;
        float newAng = Mathf.MoveTowardsAngle(curAng, desAng, turnSpeed * dt) * Mathf.Deg2Rad;
        currentDir = new Vector2(Mathf.Cos(newAng), Mathf.Sin(newAng));

        float speedBoost = elapsed > 0.14f ? 1.32f : 0.92f;
        transform.position += (Vector3)(currentDir * (moveSpeed * speedBoost * dt));
        OrientToDirection(currentDir);
    }

    private void UpdateGravityVortex(float dt)
    {
        // Decelerates smoothly into a hovering cosmic gravity well
        float slowFactor = Mathf.Lerp(1f, 0.12f, Mathf.Clamp01(elapsed / 0.65f));
        transform.position += (Vector3)(baseDir * (moveSpeed * slowFactor * dt));
        transform.Rotate(0f, 0f, -420f * dt);

        float grow = 1f + 0.35f * Mathf.Sin(elapsed * 10f) + Mathf.Clamp01(elapsed / 0.5f) * 0.35f;
        transform.localScale = baseScale * grow;

        // Pull nearby enemies inward gently
        Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position, vortexRadius);
        for (int i = 0; i < nearby.Length; i++)
        {
            var col = nearby[i];
            if (col == null) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy == null) continue;
            Vector2 toCenter = (Vector2)transform.position - (Vector2)col.transform.position;
            float dist = toCenter.magnitude;
            if (dist > 0.25f)
            {
                col.transform.position += (Vector3)(toCenter.normalized * (vortexPullForce * dt));
            }
        }

        // Tick cosmic damage
        vortexTickTimer -= dt;
        if (vortexTickTimer <= 0f)
        {
            vortexTickTimer = vortexTickInterval;
            int tickDmg = Mathf.Max(1, Mathf.RoundToInt(damage * 0.42f));
            DealAoeDamage(transform.position, vortexRadius * 0.78f, tickDmg, true);
            MagicCastVfx.SpawnImpactRing(transform.position, vortexRadius * 0.65f, secondaryColor, 0.22f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasDetonated || other == null || other.isTrigger) return;
        if (flightMode == MagicFlightMode.OrbitThenLaunch && !launchedFromOrbit) return;

        var enemy = other.GetComponent<EnemyHealth>();
        var dummy = other.GetComponent<DummyTarget>();
        var indestructible = other.GetComponent<Indestructible>();

        if (enemy != null || dummy != null)
        {
            if (flightMode == MagicFlightMode.GravityVortex) return; // Vortex damages via ticks & collapse

            if (isPiercing)
            {
                if (!hitColliders.Add(other)) return;
                if (enemy != null) enemy.TakeDamage(damage);
                else dummy?.TakeDamage(damage);
                MagicCastVfx.SpawnImpactBurst(transform.position, primaryColor, secondaryColor, 10, trailShape);
                MagicCastVfx.SpawnImpactRing(transform.position, 0.85f, primaryColor, 0.20f);
                return;
            }

            if (enemy != null) enemy.TakeDamage(damage);
            else dummy?.TakeDamage(damage);
            DetonateAndDestroy();
        }
        else if (indestructible != null)
        {
            if (flightMode == MagicFlightMode.GravityVortex)
            {
                moveSpeed = 0f;
                return;
            }
            DetonateAndDestroy();
        }
    }

    private void DetonateAndDestroy()
    {
        if (hasDetonated) return;
        hasDetonated = true;

        if (flightMode == MagicFlightMode.GravityVortex)
        {
            DealAoeDamage(transform.position, vortexRadius, damage, false);
            MagicCastVfx.SpawnImpactRing(transform.position, vortexRadius * 1.05f, primaryColor, 0.30f);
            MagicCastVfx.SpawnImpactBurst(transform.position, primaryColor, secondaryColor, 26, trailShape);
            if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.45f);
        }
        else
        {
            if (aoeOnImpactRadius > 0.1f)
            {
                DealAoeDamage(transform.position, aoeOnImpactRadius, Mathf.Max(1, Mathf.RoundToInt(damage * 0.6f)), false);
            }
            MagicCastVfx.SpawnImpactRing(transform.position, Mathf.Max(0.75f, aoeOnImpactRadius), primaryColor, 0.20f);
            MagicCastVfx.SpawnImpactBurst(transform.position, primaryColor, secondaryColor, 12, trailShape);
        }

        Destroy(gameObject);
    }

    private void DealAoeDamage(Vector2 center, float radius, int dmg, bool statusTick)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                if (statusTick) enemy.TakeStatusTickDamage(dmg);
                else enemy.TakeDamage(dmg);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(dmg);
            }
        }
    }

    private void EmitTrailParticles(float dt)
    {
        trailTimer -= dt;
        if (trailTimer > 0f) return;
        trailTimer = flightMode == MagicFlightMode.GravityVortex ? 0.03f : 0.025f;

        if (trailPs == null)
        {
            trailPs = MagicCastVfx.GetSharedParticleSystem(trailShape);
        }
        if (trailPs == null) return;

        var ep = new ParticleSystem.EmitParams();
        Vector2 jitter = Random.insideUnitCircle * (flightMode == MagicFlightMode.GravityVortex ? 0.55f : 0.12f);
        ep.position = transform.position + (Vector3)jitter;
        ep.velocity = (Vector3)(-currentDir * Random.Range(0.5f, 1.8f) + Random.insideUnitCircle * 0.8f);
        ep.startSize = Random.Range(0.14f, flightMode == MagicFlightMode.GravityVortex ? 0.36f : 0.24f);
        ep.startLifetime = Random.Range(0.18f, 0.36f);
        ep.startColor = Random.value > 0.45f ? primaryColor : secondaryColor;
        trailPs.Emit(ep, 1);
    }

    private void OrientToDirection(Vector2 dir)
    {
        if (flightMode == MagicFlightMode.GravityVortex) return;
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, ang);
    }

    private static Vector2 RotateVec(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad);
        float s = Mathf.Sin(rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
