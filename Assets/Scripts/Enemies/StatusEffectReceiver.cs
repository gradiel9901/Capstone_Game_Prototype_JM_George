using System.Collections;
using TMPro;
using UnityEngine;

public class StatusEffectReceiver : MonoBehaviour
{
    private float darknessPoisonTimer = 0f;
    private float darknessTickTimer = 0f;
    private int darknessTickDamage = 0;

    private float blackFlameTimer = 0f;
    private float blackFlameTickTimer = 0f;
    private int blackFlameTickDamage = 0;

    private float holyBurnTimer = 0f;
    private float holyBurnTickTimer = 0f;
    private float holyBurnPercentOfMax = 0.05f;
    private float ignoreDefenseFraction = 0f;
    private int cachedMaxHealth = 100;

    private float fireBurnTimer = 0f;
    private float fireBurnTickTimer = 0f;
    private int fireBurnTickDamage = 0;

    private int silverBoltStacks = 0;
    private GameObject silverBoltRingObj;
    public int SilverBoltStacks => silverBoltStacks;

    private float rootTimer = 0f;
    private GameObject rootSnareObj;
    public bool IsRooted => rootTimer > 0f;

    private float stunTimer = 0f;
    public bool IsStunned => stunTimer > 0f;

    private float slowTimer = 0f;
    private float slowFactor = 1f;
    public bool IsSlowed => slowTimer > 0f;
    public float MoveSpeedMultiplier => (rootTimer > 0f || stunTimer > 0f) ? 0f : (slowTimer > 0f ? slowFactor : 1f);

    private float bloodCorruptionTimer = 0f;
    private float bloodCorruptionTickTimer = 0f;
    private int bloodCorruptionTickDamage = 0;
    public bool HasBloodCorruption => bloodCorruptionTimer > 0f;

    private EnemyPathfinding cachedPathfinding;
    private Rigidbody2D cachedRb;

    private float defenseReduction = 0f;
    private float debuffVisualTimer = 0f;

    private SpriteRenderer cachedRenderer;
    private Color originalColor = Color.white;
    private bool hasOriginalColor = false;
    private EnemyHealth enemyHealth;
    private DummyTarget dummyTarget;
    private ParticleSystem effectParticles;

    public float ActiveDefenseReduction => (darknessPoisonTimer > 0f || blackFlameTimer > 0f) ? defenseReduction : 0f;

    private void Awake()
    {
        cachedRenderer = GetComponent<SpriteRenderer>();
        if (cachedRenderer != null)
        {
            originalColor = cachedRenderer.color;
            hasOriginalColor = true;
        }
        enemyHealth = GetComponent<EnemyHealth>();
        dummyTarget = GetComponent<DummyTarget>();
        cachedPathfinding = GetComponent<EnemyPathfinding>();
        cachedRb = GetComponent<Rigidbody2D>();
        if (enemyHealth != null) cachedMaxHealth = enemyHealth.MaxHealth;
        else if (dummyTarget != null) cachedMaxHealth = dummyTarget.MaxHealth;
    }

    public static StatusEffectReceiver GetOrAdd(GameObject target)
    {
        if (target == null) return null;
        var existing = target.GetComponent<StatusEffectReceiver>();
        return existing != null ? existing : target.AddComponent<StatusEffectReceiver>();
    }

    public void ApplyDarknessPoison(float duration, int tickDamage, float defReduction)
    {
        darknessPoisonTimer = Mathf.Max(darknessPoisonTimer, duration);
        darknessTickDamage = Mathf.Max(darknessTickDamage, Mathf.Max(1, tickDamage));
        if (darknessTickTimer <= 0f) darknessTickTimer = 0.5f;
        defenseReduction = Mathf.Max(defenseReduction, Mathf.Clamp(defReduction, 0f, 0.5f));
        EmitStatusWisps(10, 0);
    }

    public void ApplyBlackFlame(float duration, int tickDamage, float defReduction)
    {
        blackFlameTimer = Mathf.Max(blackFlameTimer, duration);
        blackFlameTickDamage = Mathf.Max(blackFlameTickDamage, Mathf.Max(1, tickDamage));
        if (blackFlameTickTimer <= 0f) blackFlameTickTimer = 0.5f;
        defenseReduction = Mathf.Max(defenseReduction, Mathf.Clamp(defReduction, 0f, 0.5f));
        EmitStatusWisps(12, 1);
    }

    public void ApplyHolyBurn(float duration, float maxHpPercentPerBurn, float ignoreDefensePct)
    {
        holyBurnTimer = Mathf.Max(holyBurnTimer, duration);
        holyBurnPercentOfMax = Mathf.Max(holyBurnPercentOfMax, maxHpPercentPerBurn);
        if (holyBurnTickTimer <= 0f) holyBurnTickTimer = 0.75f;
        ignoreDefenseFraction = Mathf.Max(ignoreDefenseFraction, Mathf.Clamp(ignoreDefensePct, 0f, 0.5f));
        EmitStatusWisps(10, 2);
    }

    public void ApplyFireBurn(float duration, int tickDamage)
    {
        fireBurnTimer = Mathf.Max(fireBurnTimer, duration);
        fireBurnTickDamage = Mathf.Max(fireBurnTickDamage, Mathf.Max(1, tickDamage));
        if (fireBurnTickTimer <= 0f) fireBurnTickTimer = 0.5f;
        EmitStatusWisps(10, 3);
    }

    public void ApplyRoot(float duration, Sprite rootSprite)
    {
        rootTimer = Mathf.Max(rootTimer, Mathf.Max(0.25f, duration));
        cachedPathfinding?.StopMoving();
        if (cachedRb != null && cachedRb.bodyType == RigidbodyType2D.Dynamic)
        {
            cachedRb.linearVelocity = Vector2.zero;
        }
        UpdateRootSnareVisual(rootSprite);
        EmitStatusWisps(12, 6);
    }

    public void ApplyBloodCorruption(float duration, int tickDamage)
    {
        bloodCorruptionTimer = Mathf.Max(bloodCorruptionTimer, duration);
        bloodCorruptionTickDamage = Mathf.Max(bloodCorruptionTickDamage, Mathf.Max(1, tickDamage));
        if (bloodCorruptionTickTimer <= 0f) bloodCorruptionTickTimer = 0.45f;
        EmitStatusWisps(10, 5);
    }

    public void ApplyStun(float duration)
    {
        stunTimer = Mathf.Max(stunTimer, Mathf.Max(0.25f, duration));
        cachedPathfinding?.StopMoving();
        if (cachedRb != null && cachedRb.bodyType == RigidbodyType2D.Dynamic)
        {
            cachedRb.linearVelocity = Vector2.zero;
        }
        SwordCombatVfx.SpawnPixelFx("Spirit_Bear_Stun", transform.position + new Vector3(0f, 0.72f, 0f), Vector2.right, 0.78f, false, 1.1f);
    }

    public void ApplySlow(float duration, float slowMultiplier = 0.50f)
    {
        slowTimer = Mathf.Max(slowTimer, Mathf.Max(0.25f, duration));
        slowFactor = Mathf.Min(slowFactor, Mathf.Clamp(slowMultiplier, 0.25f, 0.9f));
    }

    private void UpdateRootSnareVisual(Sprite rootSprite)
    {
        if (rootSnareObj == null)
        {
            Sprite spr = rootSprite != null ? rootSprite : Resources.Load<Sprite>("VFX/ShadowPool");
            if (spr == null) return;
            rootSnareObj = new GameObject("WeepingRootSnareVFX");
            rootSnareObj.transform.SetParent(transform, false);
            rootSnareObj.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            rootSnareObj.transform.localScale = new Vector3(1.1f, 0.95f, 1f);
            var sr = rootSnareObj.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = 16;
            sr.color = rootSprite != null ? new Color(0.92f, 1f, 0.92f, 0.95f) : new Color(0.25f, 0.85f, 0.42f, 0.85f);
        }
        rootSnareObj.SetActive(true);
    }

    public void ClearSilverBoltStacks()
    {
        silverBoltStacks = 0;
        if (silverBoltRingObj != null) silverBoltRingObj.SetActive(false);
    }

    public void RegisterSilverBoltHit(bool exorciseImmediately, int exorciseTrueDamage, Sprite crossSprite, out bool triggeredExorcise)
    {
        silverBoltStacks++;
        if (exorciseImmediately || silverBoltStacks >= 3)
        {
            triggeredExorcise = true;
            ClearSilverBoltStacks();

            int finalTrue = Mathf.Max(1, exorciseTrueDamage);
            if (enemyHealth != null)
            {
                enemyHealth.TakeTrueDamage(finalTrue);
            }
            else if (dummyTarget != null)
            {
                dummyTarget.TakeTrueDamage(finalTrue, new Color(0.96f, 0.88f, 1f, 1f));
            }

            EmitStatusWisps(16, 4);
            if (crossSprite != null)
            {
                StartCoroutine(SpawnExorciseCrossRoutine(crossSprite));
            }
            return;
        }

        triggeredExorcise = false;
        EmitStatusWisps(6, 4);
        UpdateSilverBoltRingVisual(silverBoltStacks);
    }

    private void UpdateSilverBoltRingVisual(int stacks)
    {
        if (silverBoltRingObj == null)
        {
            Sprite pool = Resources.Load<Sprite>("VFX/ShadowPool");
            if (pool == null) return;
            silverBoltRingObj = new GameObject("SilverBoltStackRing");
            silverBoltRingObj.transform.SetParent(transform, false);
            silverBoltRingObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            var sr = silverBoltRingObj.AddComponent<SpriteRenderer>();
            sr.sprite = pool;
            sr.sortingOrder = 15;
        }
        silverBoltRingObj.SetActive(true);
        var ringSr = silverBoltRingObj.GetComponent<SpriteRenderer>();
        if (ringSr != null)
        {
            ringSr.color = stacks == 1
                ? new Color(0.75f, 0.88f, 1f, 0.72f)
                : new Color(0.95f, 0.25f, 0.62f, 0.92f);
        }
        silverBoltRingObj.transform.localScale = Vector3.one * (stacks == 1 ? 0.58f : 0.74f);
    }

    private IEnumerator SpawnExorciseCrossRoutine(Sprite crossSprite)
    {
        var go = new GameObject("DemonicExorciseVFX");
        go.transform.position = transform.position + new Vector3(0f, 0.25f, 0f);
        go.transform.localScale = Vector3.one * 0.45f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = crossSprite;
        sr.sortingOrder = 21;
        sr.color = new Color(1f, 0.96f, 1f, 0.98f);

        float dur = 0.28f;
        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float sc = Mathf.Lerp(0.45f, 1.38f, 1f - (1f - p) * (1f - p));
            go.transform.localScale = new Vector3(sc, sc, 1f);
            sr.color = new Color(1f, 0.96f, 1f, 1f - p * p);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    public int ModifyIncomingDamage(int baseDamage)
    {
        float red = Mathf.Clamp(ActiveDefenseReduction + (holyBurnTimer > 0f ? ignoreDefenseFraction : 0f), 0f, 0.6f);
        if (red <= 0.001f) return baseDamage;
        float mult = 1f / Mathf.Max(0.25f, 1f - red);
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * mult));
    }

    private void Update()
    {
        bool anyActive = false;

        if (darknessPoisonTimer > 0f)
        {
            anyActive = true;
            darknessPoisonTimer -= Time.deltaTime;
            darknessTickTimer -= Time.deltaTime;
            if (darknessTickTimer <= 0f)
            {
                darknessTickTimer = 0.5f;
                ApplyTickDamage(darknessTickDamage, new Color(0.78f, 0.40f, 1f, 1f));
                EmitStatusWisps(5, 0);
            }
        }

        if (blackFlameTimer > 0f)
        {
            anyActive = true;
            blackFlameTimer -= Time.deltaTime;
            blackFlameTickTimer -= Time.deltaTime;
            if (blackFlameTickTimer <= 0f)
            {
                blackFlameTickTimer = 0.5f;
                ApplyTickDamage(blackFlameTickDamage, new Color(0.95f, 0.28f, 0.55f, 1f));
                EmitStatusWisps(6, 1);
            }
        }

        if (holyBurnTimer > 0f)
        {
            anyActive = true;
            holyBurnTimer -= Time.deltaTime;
            holyBurnTickTimer -= Time.deltaTime;
            if (holyBurnTickTimer <= 0f)
            {
                holyBurnTickTimer = 1.0f;
                int trueDmg = Mathf.Max(1, Mathf.RoundToInt(cachedMaxHealth * holyBurnPercentOfMax));
                ApplyTickDamage(trueDmg, new Color(1f, 0.90f, 0.35f, 1f));
                EmitStatusWisps(6, 2);
            }
        }

        if (fireBurnTimer > 0f)
        {
            anyActive = true;
            fireBurnTimer -= Time.deltaTime;
            fireBurnTickTimer -= Time.deltaTime;
            if (fireBurnTickTimer <= 0f)
            {
                fireBurnTickTimer = 0.5f;
                ApplyTickDamage(fireBurnTickDamage, new Color(1f, 0.45f, 0.14f, 1f));
                EmitStatusWisps(6, 3);
            }
        }

        if (rootTimer > 0f)
        {
            anyActive = true;
            rootTimer -= Time.deltaTime;
            cachedPathfinding?.StopMoving();
            if (cachedRb != null && cachedRb.bodyType == RigidbodyType2D.Dynamic)
            {
                cachedRb.linearVelocity = Vector2.zero;
            }
            if (rootSnareObj != null)
            {
                float s = 1.05f + 0.06f * Mathf.Sin(Time.time * 10f);
                rootSnareObj.transform.localScale = new Vector3(s, 0.95f, 1f);
            }
            if (rootTimer <= 0f && rootSnareObj != null)
            {
                rootSnareObj.SetActive(false);
            }
        }

        if (stunTimer > 0f)
        {
            anyActive = true;
            stunTimer -= Time.deltaTime;
            cachedPathfinding?.StopMoving();
            if (cachedRb != null && cachedRb.bodyType == RigidbodyType2D.Dynamic)
            {
                cachedRb.linearVelocity = Vector2.zero;
            }
        }

        if (slowTimer > 0f)
        {
            anyActive = true;
            slowTimer -= Time.deltaTime;
            if (cachedRb != null && cachedRb.bodyType == RigidbodyType2D.Dynamic)
            {
                cachedRb.linearVelocity *= Mathf.Lerp(1f, slowFactor, Time.deltaTime * 8f);
            }
            if (slowTimer <= 0f) slowFactor = 1f;
        }

        if (bloodCorruptionTimer > 0f)
        {
            anyActive = true;
            bloodCorruptionTimer -= Time.deltaTime;
            bloodCorruptionTickTimer -= Time.deltaTime;
            if (bloodCorruptionTickTimer <= 0f)
            {
                bloodCorruptionTickTimer = 0.45f;
                ApplyTickDamage(bloodCorruptionTickDamage, new Color(0.95f, 0.12f, 0.24f, 1f));
                EmitStatusWisps(7, 5);
            }
        }

        if (!anyActive)
        {
            defenseReduction = 0f;
            ignoreDefenseFraction = 0f;
            if (cachedRenderer != null && hasOriginalColor)
            {
                cachedRenderer.color = originalColor;
            }
            return;
        }

        debuffVisualTimer += Time.deltaTime;
        if (cachedRenderer != null && hasOriginalColor)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(debuffVisualTimer * 8f);
            Color tint = bloodCorruptionTimer > 0f
                ? new Color(0.92f, 0.16f, 0.24f, 1f)
                : (rootTimer > 0f
                    ? new Color(0.32f, 0.88f, 0.45f, 1f)
                    : (holyBurnTimer > 0f
                        ? new Color(1f, 0.92f, 0.48f, 1f)
                        : (fireBurnTimer > 0f
                            ? new Color(1f, 0.46f, 0.18f, 1f)
                            : (blackFlameTimer > 0f ? new Color(0.75f, 0.32f, 0.85f, 1f) : new Color(0.68f, 0.45f, 0.92f, 1f)))));
            cachedRenderer.color = Color.Lerp(originalColor, tint, 0.45f * pulse + 0.2f);
        }
    }

    private void ApplyTickDamage(int amount, Color textCol)
    {
        if (enemyHealth != null)
        {
            enemyHealth.TakeStatusTickDamage(amount);
        }
        else if (dummyTarget != null)
        {
            dummyTarget.TakeStatusTickDamage(amount, textCol);
        }
    }

    private void EmitStatusWisps(int count, int mode)
    {
        if (effectParticles == null)
        {
            effectParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StatusVFXParticles",
                transform,
                ParticleShapeKind.FlameWisp,
                16
            );
            effectParticles.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = transform.position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.55f), 0f);
            ep.velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.9f, 2.2f), 0f);
            ep.startSize = Random.Range(0.18f, 0.32f);
            ep.startLifetime = Random.Range(0.28f, 0.50f);
            if (mode == 0)
            {
                ep.startColor = (i % 2 == 0) ? new Color(0.62f, 0.18f, 0.92f, 0.9f) : new Color(0.14f, 0.06f, 0.22f, 0.9f);
            }
            else if (mode == 1)
            {
                ep.startColor = (i % 3 == 0) ? new Color(0.95f, 0.22f, 0.48f, 0.95f) : ((i % 3 == 1) ? new Color(0.68f, 0.16f, 0.92f, 0.95f) : new Color(0.08f, 0.04f, 0.12f, 0.95f));
            }
            else if (mode == 2)
            {
                ep.startColor = (i % 2 == 0) ? new Color(1f, 0.94f, 0.52f, 0.95f) : new Color(1f, 0.80f, 0.22f, 0.95f);
            }
            else if (mode == 3)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(1f, 0.82f, 0.28f, 0.96f)
                    : ((i % 3 == 1) ? new Color(1f, 0.40f, 0.12f, 0.96f) : new Color(0.95f, 0.16f, 0.10f, 0.94f));
            }
            else if (mode == 4)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.92f, 0.96f, 1f, 0.98f)
                    : ((i % 3 == 1) ? new Color(0.76f, 0.30f, 1f, 0.96f) : new Color(0.98f, 0.22f, 0.52f, 0.95f));
            }
            else if (mode == 5)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.96f, 0.12f, 0.22f, 0.98f)
                    : ((i % 3 == 1) ? new Color(0.55f, 0.04f, 0.10f, 0.96f) : new Color(1f, 0.45f, 0.50f, 0.95f));
            }
            else
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.28f, 0.92f, 0.48f, 0.96f)
                    : ((i % 3 == 1) ? new Color(0.92f, 0.28f, 0.48f, 0.94f) : new Color(0.98f, 0.90f, 0.46f, 0.92f));
            }
            effectParticles.Emit(ep, 1);
        }
    }
}
