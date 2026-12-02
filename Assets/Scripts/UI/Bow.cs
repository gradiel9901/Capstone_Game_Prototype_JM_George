using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BowSkillTheme
{
    BasicBow = 0,
    EpicDemonHour = 1,
    LegendaryBloodSoaked = 2
}

public class Bow : MonoBehaviour, IWeapon, ISkillWeapon
{
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowSpawnPoint;
    [SerializeField] private RuntimeAnimatorController playerAnimatorOverride;

    [Header("Weapon Skills (Q & E)")]
    [SerializeField] private bool enableSkills = false;
    [SerializeField] private BowSkillTheme skillTheme = BowSkillTheme.BasicBow;
    [SerializeField] private float normalAttackEnergyGain = 12f;
    [SerializeField] private Sprite skillQIcon;
    [SerializeField] private Sprite skillEIcon;
    [SerializeField] private float rollCooldown = 5f;
    [SerializeField] private float rollEnergyGain = 15f;
    [SerializeField] private float rollLungeSpeed = 9.2f;
    [SerializeField] private float rollDuration = 0.28f;
    [SerializeField] private Sprite rollWakeSprite;
    [SerializeField] private float burningFanCooldown = 10f;
    [SerializeField] private float burningFanEnergyCost = 50f;
    [SerializeField] private float burnDuration = 3f;
    [SerializeField] private float burnTickDamageMult = 0.35f;
    [SerializeField] private float burningArrowDamageMult = 1.4f;
    [SerializeField] private Sprite fireArrowSprite;
    [SerializeField] private Sprite fireFanArcSprite;

    [Header("Epic Bow: Silver Bolts (Q) & Demon Hour (E)")]
    [SerializeField] private RuntimeAnimatorController demonHourAnimatorOverride;
    [SerializeField] private float attackSpeedBoostDuration = 7.0f;
    [SerializeField] private float attackSpeedCooldownScale = 0.56f;
    [SerializeField] private float demonHourDuration = 10.0f;
    [SerializeField] private float silverBoltTrueDamageMult = 1.65f;
    [SerializeField] private float silverBoltMaxHpPercent = 0.12f;
    [SerializeField] private float demonHourHeavyDamageMult = 1.45f;
    [SerializeField] private Sprite silverBoltSprite;
    [SerializeField] private Sprite giantBoltSprite;
    [SerializeField] private Sprite exorciseCrossSprite;
    [SerializeField] private Sprite heavyShotBlastSprite;

    [Header("Legendary Bow: Weeping Mireth (Q) & Blood Soaked (E)")]
    [SerializeField] private RuntimeAnimatorController bloodSoakedAnimatorOverride;
    [SerializeField] private float mirethHealPercent = 0.40f;
    [SerializeField] private float mirethRootRadius = 6.0f;
    [SerializeField] private float mirethRootDuration = 3.0f;
    [SerializeField] private float bloodSoakedDuration = 12.0f;
    [SerializeField] private float bloodLifestealFraction = 0.15f;
    [SerializeField] private float bloodCorruptionDuration = 4.0f;
    [SerializeField] private float bloodCorruptionTickMult = 0.28f;
    [SerializeField] private float bloodBathDuration = 1.0f;
    [SerializeField] private float bloodBathSpeedMultiplier = 1.95f;
    [SerializeField] private float bloodBathEruptRadius = 2.6f;
    [SerializeField] private float bloodBathEruptDamageMult = 1.35f;
    [SerializeField] private Sprite mirethRootSprite;
    [SerializeField] private Sprite mirethAuraSprite;
    [SerializeField] private Sprite bloodBoltSprite;
    [SerializeField] private Sprite bloodSlashArcSprite;
    [SerializeField] private Sprite bloodPoolSprite;
    [SerializeField] private Sprite[] sanguinePoolFrames;

    [Header("5-Hit Bow Combo Settings")]
    [SerializeField] private float comboResetWindow = 1.35f;
    [SerializeField] private float[] comboDamageMultipliers = { 1.0f, 1.15f, 1.35f, 1.6f, 2.4f };
    [SerializeField] private float[] comboCooldowns = { 0.38f, 0.42f, 0.48f, 0.56f, 0.78f };
    [SerializeField] private float[] comboReleaseDelays = { 0.07f, 0.07f, 0.08f, 0.11f, 0.14f };
    [SerializeField] private float[] comboArrowSpeeds = { 22f, 24f, 26f, 30f, 34f };
    [SerializeField] private float[] comboArrowScales = { 0.85f, 0.85f, 0.92f, 1.2f, 1.55f };
    [SerializeField] private float[] comboShakeForces = { 0f, 0.15f, 0.25f, 0.45f, 1.2f };

    [Header("Auto-Aim Settings")]
    [SerializeField] private bool autoAimEnabled = true;
    [SerializeField] private float autoAimRadius = 12f;
    [SerializeField] private float targetRefreshRate = 0.05f;
    [SerializeField] private bool showTargetIndicator = true;

    [Header("Projectile Styling (Bow vs Crossbow)")]
    [SerializeField] private int pierceFromStepIndex = 4;
    [SerializeField] private bool sequentialBurstHit2 = false;
    [SerializeField] private float sequentialBurstDelay = 0.08f;
    [SerializeField] private float[] hit3CustomAngles;
    [SerializeField] private float[] hit4CustomAngles;
    [SerializeField] private float[] hit5CustomAngles;
    [SerializeField] private Color boltTint = Color.white;
    [SerializeField] private Color finisherBoltTint = new Color(1f, 0.88f, 0.42f, 1f);
    [SerializeField] private Color projectileTrailColor = Color.clear;
    [SerializeField] private Color reticleEnemyColor = new Color(1f, 0.86f, 0.32f, 0.92f);

    [Header("Custom Particle Effects")]
    [SerializeField] private ParticleSystem burstParticles;
    [SerializeField] private int[] comboParticleBurstCounts = { 0, 0, 0, 0, 0 };
    [SerializeField] private Color burstPrimaryColor = new Color(0.55f, 1f, 0.45f, 1f);
    [SerializeField] private Color burstSecondaryColor = new Color(0.18f, 0.86f, 0.48f, 0.95f);
    [SerializeField] private Color burstAccentColor = new Color(1f, 0.92f, 0.48f, 0.95f);

    readonly int FIRE_HASH = Animator.StringToHash("Fire");

    private Animator myAnimator;
    private SpriteRenderer mySpriteRenderer;
    private Coroutine fireRoutine;
    private Transform currentTarget;
    private WeaponAutoAim.TargetKind currentTargetKind = WeaponAutoAim.TargetKind.None;
    private float targetRefreshTimer = 0f;
    private int currentComboIndex = 0;
    private int lastAttackStepIndex = 0;
    private float lastAttackTime = -999f;
    private ParticleSystem bowWindParticles;
    private ParticleSystem bowFireParticles;
    private ParticleSystem demonHourParticles;
    private ParticleSystem bloodParticles;
    private ParticleSystem bloodDarkMistPs;
    private ParticleSystem mirethParticles;

    private float attackSpeedBoostRemaining = 0f;
    private float demonHourRemaining = 0f;
    private float demonHourAuraTimer = 0f;
    private GameObject silverSurgeAuraObj;
    private GameObject lastSilverBoltTarget;

    private float bloodSoakedRemaining = 0f;
    private float bloodAuraTimer = 0f;
    private float bloodBathCooldownRemaining = 0f;
    private bool isBloodBathActive = false;
    private float bloodLifestealRemainder = 0f;
    private GameObject bloodOminousAuraObj;
    private Texture2D bloodOminousAuraTex;
    private GameObject activeBloodBathPoolObj;

    public int CurrentComboStep => lastAttackStepIndex + 1;
    public Transform CurrentTarget => currentTarget;
    public WeaponAutoAim.TargetKind CurrentTargetKind => currentTargetKind;
    public float NormalAttackEnergyGain => normalAttackEnergyGain;
    public bool IsDemonHourActive => skillTheme == BowSkillTheme.EpicDemonHour && demonHourRemaining > 0f;
    public bool IsBloodSoakedActive => skillTheme == BowSkillTheme.LegendaryBloodSoaked && bloodSoakedRemaining > 0f;
    public bool IsBloodBathActive => isBloodBathActive;
    public bool IsAttackSpeedBoostActive => skillTheme == BowSkillTheme.EpicDemonHour && attackSpeedBoostRemaining > 0f;
    public bool IsSkillQActive => IsAttackSpeedBoostActive;
    public float UltimateActiveRemaining => IsDemonHourActive ? demonHourRemaining : (IsBloodSoakedActive ? bloodSoakedRemaining : 0f);
    public float UltimateActiveDuration => skillTheme == BowSkillTheme.EpicDemonHour
        ? Mathf.Max(0.1f, demonHourDuration)
        : (skillTheme == BowSkillTheme.LegendaryBloodSoaked ? Mathf.Max(0.1f, bloodSoakedDuration) : 1f);
    public string UltimateActiveLabel => IsDemonHourActive ? "DEMON" : (IsBloodSoakedActive ? "BLOOD" : "");
    public float MaxEnergyCapacity => skillTheme == BowSkillTheme.LegendaryBloodSoaked ? 700f : 0f;

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
        mySpriteRenderer = GetComponent<SpriteRenderer>();
    }

    private RuntimeAnimatorController GetCurrentExpectedOverride()
    {
        if (IsDemonHourActive && demonHourAnimatorOverride != null) return demonHourAnimatorOverride;
        if (IsBloodSoakedActive && bloodSoakedAnimatorOverride != null) return bloodSoakedAnimatorOverride;
        return playerAnimatorOverride;
    }

    private void OnEnable()
    {
        PlayerController.Instance?.SetWeaponAnimatorOverride(GetCurrentExpectedOverride());
    }

    private void Start()
    {
        PlayerController.Instance?.SetWeaponAnimatorOverride(GetCurrentExpectedOverride());
    }

    private void OnDisable()
    {
        currentTarget = null;
        WeaponAutoAim.HideIndicatorFor(this);
        ClearSilverSurgeAura();
        ClearBloodSoakedAura();
        PlayerController.Instance?.CancelBloodBathSubmerge();
        if (activeBloodBathPoolObj != null)
        {
            Destroy(activeBloodBathPoolObj);
            activeBloodBathPoolObj = null;
        }
        isBloodBathActive = false;
        attackSpeedBoostRemaining = 0f;
        demonHourRemaining = 0f;
        bloodSoakedRemaining = 0f;
        bloodLifestealRemainder = 0f;

        if (fireRoutine != null)
        {
            StopCoroutine(fireRoutine);
            fireRoutine = null;
        }
        bool anotherOverrider = ActiveWeapon.Instance != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != (MonoBehaviour)this
            && (ActiveWeapon.Instance.CurrentActiveWeapon is Sword
                || ActiveWeapon.Instance.CurrentActiveWeapon is Bow
                || ActiveWeapon.Instance.CurrentActiveWeapon is Staff);
        if (!anotherOverrider)
        {
            PlayerController.Instance?.SetWeaponAnimatorOverride(null);
        }
    }

    private void Update()
    {
        RefreshAutoAimTarget(false);
        UpdateTargetIndicator();
        AimInDirection();
        UpdateEpicBowTimers();
        UpdateLegendaryBowTimers();
    }

    public float GetLastAttackCooldown()
    {
        float cd;
        if (comboCooldowns == null || comboCooldowns.Length == 0)
        {
            cd = weaponInfo != null ? weaponInfo.weaponCooldown : 0.7f;
        }
        else
        {
            int idx = Mathf.Clamp(lastAttackStepIndex, 0, comboCooldowns.Length - 1);
            cd = comboCooldowns[idx];
        }
        if (IsAttackSpeedBoostActive)
        {
            cd *= Mathf.Clamp(attackSpeedCooldownScale, 0.35f, 1f);
        }
        else if (IsBloodSoakedActive)
        {
            cd *= 0.82f;
        }
        return cd;
    }

    public void Attack()
    {
        if (isBloodBathActive) return;

        if (Time.time - lastAttackTime > comboResetWindow)
        {
            currentComboIndex = 0;
        }

        int stepIdx = currentComboIndex;
        lastAttackStepIndex = stepIdx;
        lastAttackTime = Time.time;
        currentComboIndex = (currentComboIndex + 1) % 5;

        RefreshAutoAimTarget(true);
        Vector2 dir = GetPlayerToTargetOrAimDirection();
        RotateWeapon(dir);
        PlayerController.Instance?.TriggerAttackAnimation(stepIdx + 1, dir);

        if (IsDemonHourActive)
        {
            // All 5 attacks in Demon Hour are heavy giant crossbow blasts with strong recoil
            float recoil = 4.4f + stepIdx * 0.45f;
            PlayerController.Instance?.ApplyAttackLunge(recoil, 0.13f, -dir);
        }
        else if (IsBloodSoakedActive)
        {
            // Fluid blood-soaked acrobatic momentum across dual-crossbow steps
            float dash = stepIdx == 4 ? 5.2f : (stepIdx == 3 ? 4.2f : 2.6f);
            Vector2 lungeVec = stepIdx == 4 ? -dir : dir;
            PlayerController.Instance?.ApplyAttackLunge(dash, stepIdx == 4 ? 0.12f : 0.08f, lungeVec);
        }
        else
        {
            // Hits 4 & 5 step back from heavy recoil when firing
            if (stepIdx == 3)
            {
                PlayerController.Instance?.ApplyAttackLunge(4.5f, 0.12f, -dir);
            }
            else if (stepIdx == 4)
            {
                PlayerController.Instance?.ApplyAttackLunge(5.2f, 0.14f, -dir);
            }
        }

        float delay = stepIdx < comboReleaseDelays.Length ? comboReleaseDelays[stepIdx] : 0.08f;
        if (IsAttackSpeedBoostActive) delay *= 0.65f;
        else if (IsBloodSoakedActive) delay *= 0.72f;
        if (fireRoutine != null) StopCoroutine(fireRoutine);
        fireRoutine = StartCoroutine(FireComboArrowsRoutine(stepIdx, currentTarget, dir, delay));
    }

    private Vector2 ComputeFireDirection(Transform lockedTarget, Vector2 fallbackDir)
    {
        Transform target = lockedTarget;
        if (autoAimEnabled && !WeaponAutoAim.IsValidTarget(target))
        {
            RefreshAutoAimTarget(true);
            target = currentTarget;
        }

        Vector2 fireDir = fallbackDir;
        if (autoAimEnabled && WeaponAutoAim.IsValidTarget(target) && arrowSpawnPoint != null)
        {
            Vector2 targetPoint = WeaponAutoAim.GetTargetAimPoint(target);
            Vector2 spawnDelta = targetPoint - (Vector2)arrowSpawnPoint.position;
            if (spawnDelta.sqrMagnitude > 0.02f)
            {
                fireDir = spawnDelta.normalized;
            }
            else if (PlayerController.Instance != null)
            {
                Vector2 playerDelta = targetPoint - (Vector2)PlayerController.Instance.transform.position;
                if (playerDelta.sqrMagnitude > 0.0001f) fireDir = playerDelta.normalized;
            }
        }
        return fireDir;
    }

    private IEnumerator FireComboArrowsRoutine(int stepIdx, Transform lockedTarget, Vector2 fallbackDir, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector2 fireDir = ComputeFireDirection(lockedTarget, fallbackDir);
        RotateWeapon(fireDir);

        if (stepIdx == 1 && sequentialBurstHit2)
        {
            SpawnArrowsForStep(stepIdx, fireDir, new float[] { 0f });
            if (sequentialBurstDelay > 0f) yield return new WaitForSeconds(sequentialBurstDelay);
            Vector2 secondDir = ComputeFireDirection(lockedTarget, fireDir);
            RotateWeapon(secondDir);
            SpawnArrowsForStep(stepIdx, secondDir, new float[] { 0f });
        }
        else
        {
            SpawnArrowsForStep(stepIdx, fireDir);
        }

        fireRoutine = null;
    }

    public void SpawnArrowsForStep(int stepIdx, Vector2 dir, float[] overrideAngles = null)
    {
        if (arrowPrefab == null || arrowSpawnPoint == null) return;
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 50;
        float dmgMult = stepIdx < comboDamageMultipliers.Length ? comboDamageMultipliers[stepIdx] : 1f;
        bool inDemonHour = IsDemonHourActive;
        bool inBloodSoaked = IsBloodSoakedActive;
        if (inDemonHour) dmgMult *= demonHourHeavyDamageMult;
        else if (inBloodSoaked) dmgMult *= 1.25f;
        int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * dmgMult));
        float speed = (stepIdx < comboArrowSpeeds.Length ? comboArrowSpeeds[stepIdx] : 22f) + (inDemonHour ? 8f : (inBloodSoaked ? 9f : 0f));
        float scale = (stepIdx < comboArrowScales.Length ? comboArrowScales[stepIdx] : 0.85f) * (inDemonHour ? 1.45f : (inBloodSoaked ? 1.25f : 1f));
        float shake = stepIdx < comboShakeForces.Length ? comboShakeForces[stepIdx] : 0f;
        if (inDemonHour) shake = Mathf.Max(shake, 0.55f + stepIdx * 0.24f);
        else if (inBloodSoaked) shake = Mathf.Max(shake, 0.25f + stepIdx * 0.16f);

        float[] angles;
        if (overrideAngles != null && overrideAngles.Length > 0) angles = overrideAngles;
        else if (inBloodSoaked)
        {
            if (stepIdx == 0) angles = new float[] { -3.2f, 3.2f };
            else if (stepIdx == 1) angles = new float[] { -2.2f, 2.2f };
            else if (stepIdx == 2) angles = new float[] { -14f, -4.5f, 4.5f, 14f };
            else if (stepIdx == 3) angles = new float[] { -3.8f, 3.8f };
            else angles = new float[] { -18f, -9f, 0f, 9f, 18f };
        }
        else if (stepIdx == 1) angles = new float[] { -4.5f, 4.5f };
        else if (stepIdx == 2) angles = (hit3CustomAngles != null && hit3CustomAngles.Length > 0) ? hit3CustomAngles : new float[] { -10f, 0f, 10f };
        else if (stepIdx == 3 && hit4CustomAngles != null && hit4CustomAngles.Length > 0) angles = hit4CustomAngles;
        else if (stepIdx == 4 && hit5CustomAngles != null && hit5CustomAngles.Length > 0) angles = hit5CustomAngles;
        else angles = new float[] { 0f };

        bool piercing = inDemonHour || inBloodSoaked || stepIdx >= pierceFromStepIndex;

        for (int i = 0; i < angles.Length; i++)
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, baseAngle + angles[i]);
            GameObject newArrow = Instantiate(arrowPrefab, arrowSpawnPoint.position, rot);
            newArrow.transform.localScale = Vector3.one * scale;

            var proj = newArrow.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.UpdateProjectileRange((weaponInfo != null ? weaponInfo.weaponRange : 12f) + (inDemonHour || inBloodSoaked ? 3f : 0f));
                proj.UpdateMoveSpeed(speed);
                if (piercing) proj.SetPiercing(true);
                if (inDemonHour)
                {
                    proj.SetCustomVfxColor(new Color(0.95f, 0.22f, 0.54f, 1f));
                }
                else if (inBloodSoaked)
                {
                    proj.SetCustomVfxColor(new Color(0.95f, 0.12f, 0.24f, 1f));
                }
                else if (projectileTrailColor.a > 0.01f)
                {
                    proj.SetCustomVfxColor(stepIdx == 4 ? finisherBoltTint : projectileTrailColor);
                }
            }

            var ds = newArrow.GetComponent<DamageSource>();
            if (ds != null)
            {
                ds.SetDamage(dmg);
                if (skillTheme == BowSkillTheme.EpicDemonHour)
                {
                    ds.SetHitCallback(target => HandleSilverBoltTargetHit(target, baseDmg));
                }
                else if (inBloodSoaked)
                {
                    bool heavyBloodHit = stepIdx >= 3;
                    ds.SetHitCallback(target =>
                    {
                        HandleBloodHitTarget(target, dmg);
                        if (target != null) BowCombatVfx.PlayLegendaryBloodTargetHitVfx(target.transform.position, heavyBloodHit);
                    });
                }
                else if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
                {
                    bool isMirethFinisher = stepIdx == 4;
                    ds.SetHitCallback(target =>
                    {
                        if (target != null) BowCombatVfx.PlayLegendaryMirethTargetHitVfx(target.transform.position, isMirethFinisher);
                    });
                }
            }

            var arrowSr = newArrow.GetComponent<SpriteRenderer>();
            if (arrowSr != null)
            {
                if (inDemonHour && giantBoltSprite != null)
                {
                    arrowSr.sprite = giantBoltSprite;
                    arrowSr.color = Color.white;
                }
                else if (inBloodSoaked && bloodBoltSprite != null)
                {
                    arrowSr.sprite = bloodBoltSprite;
                    arrowSr.color = Color.white;
                }
                else if (skillTheme == BowSkillTheme.EpicDemonHour && silverBoltSprite != null)
                {
                    arrowSr.sprite = silverBoltSprite;
                    arrowSr.color = Color.white;
                }
                else if (stepIdx == 4) arrowSr.color = finisherBoltTint;
                else if (boltTint != Color.white) arrowSr.color = boltTint;
            }

            if (inDemonHour)
            {
                var tr = newArrow.GetComponent<TrailRenderer>();
                if (tr != null)
                {
                    tr.startColor = new Color(0.98f, 0.25f, 0.56f, 1f);
                    tr.endColor = new Color(0.45f, 0.12f, 0.85f, 0f);
                }
            }
            else if (inBloodSoaked)
            {
                var tr = newArrow.GetComponent<TrailRenderer>();
                if (tr != null)
                {
                    tr.startColor = new Color(0.98f, 0.14f, 0.26f, 1f);
                    tr.endColor = new Color(0.32f, 0.02f, 0.08f, 0f);
                }
            }
            else if (projectileTrailColor.a > 0.01f)
            {
                var tr = newArrow.GetComponent<TrailRenderer>();
                if (tr != null)
                {
                    Color startCol = stepIdx == 4 ? finisherBoltTint : projectileTrailColor;
                    Color endCol = new Color(projectileTrailColor.r, projectileTrailColor.g, projectileTrailColor.b, 0f);
                    tr.startColor = startCol;
                    tr.endColor = endCol;
                }
            }
        }

        if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
        {
            BowCombatVfx.PlayLegendaryShotVfx(stepIdx, arrowSpawnPoint.position, dir, inBloodSoaked);
            if (inBloodSoaked)
            {
                if (stepIdx == 2 || stepIdx == 4)
                    SpawnBloodSlashArcVfx(dir, stepIdx == 4 ? 1.45f : 1.05f);
                EmitBloodParticles(arrowSpawnPoint.position, 14 + stepIdx * 5, true);
            }
            else
            {
                EmitMirethParticles(arrowSpawnPoint.position, 8 + stepIdx * 4);
            }
        }
        else if (skillTheme == BowSkillTheme.EpicDemonHour)
        {
            BowCombatVfx.PlayEpicShotVfx(stepIdx, arrowSpawnPoint.position, dir, inDemonHour);
            if (inDemonHour)
            {
                SpawnHeavyShotBlastVfx(dir, stepIdx);
                EmitDemonHourParticles(arrowSpawnPoint.position, 14 + stepIdx * 4, true);
            }
            else
            {
                EmitDemonHourParticles(arrowSpawnPoint.position, 6 + stepIdx * 2, true);
            }
        }
        else
        {
            BowCombatVfx.PlayBasicShotVfx(stepIdx, arrowSpawnPoint.position, dir);
        }

        EmitStepBurstParticles(stepIdx, dir);

        if (shake > 0f && ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(shake);
        }
    }

    private void EmitStepBurstParticles(int stepIdx, Vector2 forward)
    {
        if (burstParticles == null || comboParticleBurstCounts == null || stepIdx >= comboParticleBurstCounts.Length) return;
        int count = comboParticleBurstCounts[stepIdx];
        if (count <= 0) return;

        Vector3 origin = arrowSpawnPoint != null ? arrowSpawnPoint.position : transform.position;
        Vector2 fwd = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(fwd.y, fwd.x);
        bool isFinisher = stepIdx == 4;

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            if (isFinisher)
            {
                bool vortexLeaf = i % 3 == 0;
                float ringAng = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                Vector2 radial = new Vector2(Mathf.Cos(ringAng), Mathf.Sin(ringAng));
                if (vortexLeaf)
                {
                    ep.position = origin + new Vector3(radial.x * 0.45f, radial.y * 0.45f, 0f);
                    ep.velocity = new Vector3(fwd.x * Random.Range(3.2f, 6.2f) + radial.x * 1.4f, fwd.y * Random.Range(3.2f, 6.2f) + radial.y * 1.4f, 0f);
                    ep.startSize = Random.Range(0.26f, 0.56f);
                }
                else
                {
                    ep.position = origin + new Vector3(radial.x * 0.25f, radial.y * 0.25f, 0f);
                    ep.velocity = new Vector3(radial.x * Random.Range(2.0f, 4.8f), radial.y * Random.Range(2.0f, 4.8f), 0f);
                    ep.startSize = Random.Range(0.22f, 0.48f);
                }
            }
            else
            {
                float spread = stepIdx == 2 ? 0.95f : (stepIdx == 3 ? 0.65f : 0.75f);
                float ang = baseAngle + Random.Range(-spread, spread);
                Vector2 vDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float spd = Random.Range(1.8f, 4.4f + stepIdx * 0.45f);
                ep.position = origin + new Vector3(vDir.x * Random.Range(0f, 0.3f), vDir.y * Random.Range(0f, 0.3f), 0f);
                ep.velocity = new Vector3(vDir.x * spd, vDir.y * spd + Random.Range(-0.2f, 0.6f), 0f);
                ep.startSize = Random.Range(0.18f, 0.42f);
            }

            ep.startColor = (i % 4 == 0)
                ? burstAccentColor
                : (i % 2 == 0 ? burstPrimaryColor : burstSecondaryColor);
            ep.startLifetime = Random.Range(0.35f, 0.78f);
            burstParticles.Emit(ep, 1);
        }
    }

    private void RefreshAutoAimTarget(bool forceImmediate)
    {
        if (!autoAimEnabled || PlayerController.Instance == null)
        {
            currentTarget = null;
            currentTargetKind = WeaponAutoAim.TargetKind.None;
            return;
        }

        if (!forceImmediate)
        {
            targetRefreshTimer -= Time.deltaTime;
            if (targetRefreshTimer > 0f && WeaponAutoAim.IsValidTarget(currentTarget))
            {
                return;
            }
        }
        targetRefreshTimer = targetRefreshRate;

        float radius = autoAimRadius > 0f ? autoAimRadius : (weaponInfo != null ? weaponInfo.weaponRange : 12f);
        currentTarget = WeaponAutoAim.FindClosestTarget(
            PlayerController.Instance.transform.position,
            radius,
            out currentTargetKind,
            PlayerController.Instance.transform);
    }

    private void UpdateTargetIndicator()
    {
        if (showTargetIndicator && autoAimEnabled && WeaponAutoAim.IsValidTarget(currentTarget))
        {
            Color tint = currentTargetKind == WeaponAutoAim.TargetKind.Breakable
                ? new Color(1f, 0.78f, 0.48f, 0.85f)
                : reticleEnemyColor;
            WeaponAutoAim.UpdateIndicator(this, currentTarget, tint);
        }
        else
        {
            WeaponAutoAim.HideIndicatorFor(this);
        }
    }

    private Vector2 GetPlayerToTargetOrAimDirection()
    {
        if (autoAimEnabled && WeaponAutoAim.IsValidTarget(currentTarget) && PlayerController.Instance != null)
        {
            Vector2 targetPoint = WeaponAutoAim.GetTargetAimPoint(currentTarget);
            Vector2 delta = targetPoint - (Vector2)PlayerController.Instance.transform.position;
            if (delta.sqrMagnitude > 0.0001f) return delta.normalized;
        }

        return PlayerController.Instance != null ? PlayerController.Instance.GetAimDirection() : Vector2.right;
    }

    private void AimInDirection()
    {
        if (PlayerController.Instance == null || ActiveWeapon.Instance == null) return;
        RotateWeapon(GetPlayerToTargetOrAimDirection());
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.25f, 0.6f);
        float radius = autoAimRadius > 0f ? autoAimRadius : (weaponInfo != null ? weaponInfo.weaponRange : 12f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }

    private void RotateWeapon(Vector2 dir)
    {
        if (ActiveWeapon.Instance == null || dir.sqrMagnitude <= 0.0001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        if (mySpriteRenderer != null) mySpriteRenderer.flipY = Mathf.Abs(angle) > 90f;
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }

    public SkillInfo GetSkillQInfo()
    {
        if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
        {
            return new SkillInfo
            {
                skillName = "Weeping Goddess Mireth",
                cooldown = rollCooldown,
                energyCost = 0f,
                energyGain = rollEnergyGain,
                icon = skillQIcon,
                accentColor = new Color(0.32f, 0.96f, 0.62f, 1f)
            };
        }

        if (skillTheme == BowSkillTheme.EpicDemonHour)
        {
            return new SkillInfo
            {
                skillName = "Silver Bolts",
                cooldown = rollCooldown,
                energyCost = 0f,
                energyGain = rollEnergyGain,
                icon = skillQIcon,
                accentColor = new Color(0.75f, 0.88f, 1f, 1f)
            };
        }

        return new SkillInfo
        {
            skillName = "Roll",
            cooldown = rollCooldown,
            energyCost = 0f,
            energyGain = rollEnergyGain,
            icon = skillQIcon,
            accentColor = new Color(0.42f, 0.94f, 0.58f, 1f)
        };
    }

    public SkillInfo GetSkillEInfo()
    {
        if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
        {
            return new SkillInfo
            {
                skillName = "Blood Soaked",
                cooldown = burningFanCooldown,
                energyCost = burningFanEnergyCost,
                energyGain = 0f,
                icon = skillEIcon,
                accentColor = new Color(0.92f, 0.12f, 0.24f, 1f)
            };
        }

        if (skillTheme == BowSkillTheme.EpicDemonHour)
        {
            return new SkillInfo
            {
                skillName = "Demon Hour",
                cooldown = burningFanCooldown,
                energyCost = burningFanEnergyCost,
                energyGain = 0f,
                icon = skillEIcon,
                accentColor = new Color(0.96f, 0.22f, 0.52f, 1f)
            };
        }

        return new SkillInfo
        {
            skillName = "Burning Volley",
            cooldown = burningFanCooldown,
            energyCost = burningFanEnergyCost,
            energyGain = 0f,
            icon = skillEIcon,
            accentColor = new Color(1f, 0.45f, 0.16f, 1f)
        };
    }

    public bool CanUseSkillQ() => enableSkills && !isBloodBathActive;

    public bool CanUseSkillE()
    {
        if (!enableSkills || isBloodBathActive) return false;
        return PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy + 0.01f >= burningFanEnergyCost;
    }

    public void UseSkillQ()
    {
        if (!CanUseSkillQ() || PlayerController.Instance == null) return;
        if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
        {
            Vector2 aimDir = PlayerController.Instance.GetAimDirection();
            PlayerController.Instance.TriggerSkillQAnimation(aimDir);
            ActivateMirethSkill();
            return;
        }

        if (skillTheme == BowSkillTheme.EpicDemonHour)
        {
            Vector2 aimDir = PlayerController.Instance.GetAimDirection();
            PlayerController.Instance.TriggerSkillQAnimation(aimDir);
            ActivateSilverSurge();
            return;
        }

        Vector2 rollDir = PlayerController.Instance.GetAimDirection();
        if (rollDir.sqrMagnitude < 0.0001f) rollDir = Vector2.right;
        rollDir.Normalize();

        PlayerController.Instance.TriggerSkillQAnimation(rollDir);
        PlayerController.Instance.ApplyAttackLunge(rollLungeSpeed, rollDuration, rollDir);
        PlayerHealth.Instance?.GrantTemporaryInvulnerability(rollDuration);

        StartCoroutine(RollTrailRoutine(rollDir));
    }

    public void UseSkillE()
    {
        if (!enableSkills || PlayerController.Instance == null) return;
        RefreshAutoAimTarget(true);
        Vector2 fireDir = GetPlayerToTargetOrAimDirection();
        if (fireDir.sqrMagnitude < 0.0001f) fireDir = Vector2.right;
        fireDir.Normalize();

        if (skillTheme == BowSkillTheme.LegendaryBloodSoaked)
        {
            RotateWeapon(fireDir);
            PlayerController.Instance.TriggerSkillEAnimation(fireDir);
            ActivateBloodSoaked();
            return;
        }

        if (skillTheme == BowSkillTheme.EpicDemonHour)
        {
            RotateWeapon(fireDir);
            PlayerController.Instance.TriggerSkillEAnimation(fireDir);
            ActivateDemonHour();
            return;
        }

        RotateWeapon(fireDir);
        PlayerController.Instance.TriggerSkillEAnimation(fireDir);
        StartCoroutine(BurningFanVolleyRoutine(fireDir));
    }

    public bool TryActivateBloodBathDash()
    {
        if (!IsBloodSoakedActive || isBloodBathActive || bloodBathCooldownRemaining > 0f || PlayerController.Instance == null)
        {
            return false;
        }

        isBloodBathActive = true;
        bloodBathCooldownRemaining = 0.45f;
        Vector3 startPos = PlayerController.Instance.transform.position;
        SpawnBloodBathPool(startPos);
        BowCombatVfx.PlayLegendaryBloodBathSubmergeVfx(startPos);
        EmitBloodParticles(startPos + new Vector3(0f, 0.25f, 0f), 26, true);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.35f);

        float trailEmitAcc = 0f;
        float poolAnimAcc = 0f;
        float poolTickAcc = 0f;
        int poolFrameIdx = 0;
        var poolSr = activeBloodBathPoolObj != null ? activeBloodBathPoolObj.GetComponent<SpriteRenderer>() : null;
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 80;
        int poolTickDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * 0.45f));

        PlayerController.Instance.BeginBloodBathSubmerge(
            bloodBathDuration,
            bloodBathSpeedMultiplier,
            pos =>
            {
                Vector3 wp = new Vector3(pos.x, pos.y, 0f);
                if (activeBloodBathPoolObj != null)
                {
                    float pulse = 1.18f + 0.08f * Mathf.Sin(Time.time * 14f);
                    activeBloodBathPoolObj.transform.position = wp + new Vector3(0f, 0.04f, 0f);
                    activeBloodBathPoolObj.transform.localScale = new Vector3(pulse, pulse * 0.92f, 1f);
                    if (poolSr != null && sanguinePoolFrames != null && sanguinePoolFrames.Length > 0)
                    {
                        poolAnimAcc += Time.deltaTime;
                        if (poolAnimAcc >= 0.065f)
                        {
                            poolAnimAcc = 0f;
                            poolFrameIdx = (poolFrameIdx + 1) % sanguinePoolFrames.Length;
                            poolSr.sprite = sanguinePoolFrames[poolFrameIdx];
                        }
                    }
                }
                trailEmitAcc += Time.deltaTime;
                if (trailEmitAcc >= 0.055f)
                {
                    trailEmitAcc = 0f;
                    EmitBloodParticles(wp + new Vector3(0f, 0.14f, 0f), 5, false);
                }
                // Vladimir W: continuously drain/corrupt enemies touched by Sanguine Pool every 0.25s
                poolTickAcc += Time.deltaTime;
                if (poolTickAcc >= 0.25f)
                {
                    poolTickAcc = 0f;
                    Collider2D[] subHits = Physics2D.OverlapCircleAll(pos, 1.55f);
                    var damaged = new HashSet<GameObject>();
                    for (int i = 0; i < subHits.Length; i++)
                    {
                        Collider2D c = subHits[i];
                        if (c == null) continue;
                        var eh = c.GetComponent<EnemyHealth>();
                        var dummy = c.GetComponent<DummyTarget>();
                        if (eh == null && dummy == null) continue;
                        if (!damaged.Add(c.gameObject)) continue;
                        if (eh != null) eh.TakeDamage(poolTickDmg);
                        else if (dummy != null) dummy.TakeDamage(poolTickDmg);
                        HandleBloodHitTarget(c.gameObject, poolTickDmg);
                    }
                }
            },
            () =>
            {
                isBloodBathActive = false;
                if (activeBloodBathPoolObj != null)
                {
                    Destroy(activeBloodBathPoolObj);
                    activeBloodBathPoolObj = null;
                }
                if (PlayerController.Instance != null)
                {
                    OnBloodBathEmerge(PlayerController.Instance.transform.position);
                }
            }
        );

        return true;
    }

    private IEnumerator RollTrailRoutine(Vector2 rollDir)
    {
        Vector2 backwardDir = -rollDir;
        if (PlayerController.Instance != null)
        {
            BowCombatVfx.PlayBasicRollVfx(PlayerController.Instance.transform.position, rollDir);
        }
        if (rollWakeSprite != null && PlayerController.Instance != null)
        {
            var wake = new GameObject("BowRollWakeVFX");
            wake.transform.position = PlayerController.Instance.transform.position + new Vector3(0f, 0.25f, 0f);
            float ang = Mathf.Atan2(rollDir.y, rollDir.x) * Mathf.Rad2Deg;
            wake.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            var sr = wake.AddComponent<SpriteRenderer>();
            sr.sprite = rollWakeSprite;
            sr.sortingOrder = 14;
            sr.color = new Color(0.55f, 1f, 0.68f, 0.92f);
            StartCoroutine(FadeAndDestroySpriteRoutine(wake, sr, 0.36f, 1.35f));
        }

        EmitBowSkillParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.35f, 0f), 14, false);

        // Fire 2 trail arrows staggered cleanly along her roll path
        yield return new WaitForSeconds(0.08f);
        if (PlayerController.Instance != null)
        {
            Vector3 p1 = PlayerController.Instance.transform.position + new Vector3(0f, 0.35f, 0f);
            SpawnTrailArrow(p1, Quaternion.Euler(0f, 0f, -6f) * backwardDir);
            EmitBowSkillParticles(p1, 8, false);
        }

        yield return new WaitForSeconds(0.11f);
        if (PlayerController.Instance != null)
        {
            Vector3 p2 = PlayerController.Instance.transform.position + new Vector3(0f, 0.35f, 0f);
            SpawnTrailArrow(p2, Quaternion.Euler(0f, 0f, 6f) * backwardDir);
            EmitBowSkillParticles(p2, 8, false);
        }
    }

    private void SpawnTrailArrow(Vector3 spawnPos, Vector2 dir)
    {
        if (arrowPrefab == null) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        GameObject arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.Euler(0f, 0f, angle));
        arrow.transform.localScale = Vector3.one * 0.92f;

        var proj = arrow.GetComponent<Projectile>();
        if (proj != null)
        {
            proj.UpdateProjectileRange(weaponInfo != null ? weaponInfo.weaponRange : 12f);
            proj.UpdateMoveSpeed(24f);
            proj.SetCustomVfxColor(new Color(0.45f, 1f, 0.65f, 1f));
        }

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 50;
        var ds = arrow.GetComponent<DamageSource>();
        if (ds != null) ds.SetDamage(baseDmg);

        var sr = arrow.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(0.68f, 1f, 0.78f, 1f);
    }

    private IEnumerator BurningFanVolleyRoutine(Vector2 dir)
    {
        yield return new WaitForSeconds(0.08f);
        Vector3 origin = arrowSpawnPoint != null
            ? arrowSpawnPoint.position
            : (PlayerController.Instance != null ? PlayerController.Instance.transform.position + (Vector3)(dir * 0.45f) + new Vector3(0f, 0.45f, 0f) : transform.position);

        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        BowCombatVfx.PlayBasicFireFanVfx(origin, dir);
        if (fireFanArcSprite != null)
        {
            var arc = new GameObject("BurningFanArcVFX");
            arc.transform.position = origin;
            arc.transform.rotation = Quaternion.Euler(0f, 0f, baseAngle);
            arc.transform.localScale = Vector3.one * 1.15f;
            var sr = arc.AddComponent<SpriteRenderer>();
            sr.sprite = fireFanArcSprite;
            sr.sortingOrder = 17;
            sr.color = new Color(1f, 0.72f, 0.35f, 0.96f);
            StartCoroutine(FadeAndDestroySpriteRoutine(arc, sr, 0.32f, 1.6f));
        }

        EmitBowSkillParticles(origin, 28, true);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.85f);

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 50;
        int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * burningArrowDamageMult));
        int tickDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * burnTickDamageMult));
        float[] fanAngles = { -18f, 0f, 18f };

        for (int i = 0; i < fanAngles.Length; i++)
        {
            SpawnBurningArrow(origin, baseAngle + fanAngles[i], dmg, tickDmg);
        }
    }

    private void SpawnBurningArrow(Vector3 origin, float angleDeg, int dmg, int burnTickDamage)
    {
        if (arrowPrefab == null) return;
        GameObject arrow = Instantiate(arrowPrefab, origin, Quaternion.Euler(0f, 0f, angleDeg));
        arrow.transform.localScale = Vector3.one * 1.25f;

        var proj = arrow.GetComponent<Projectile>();
        if (proj != null)
        {
            proj.UpdateProjectileRange((weaponInfo != null ? weaponInfo.weaponRange : 12f) + 2f);
            proj.UpdateMoveSpeed(26f);
            proj.SetCustomVfxColor(new Color(1f, 0.45f, 0.14f, 1f));
        }

        var ds = arrow.GetComponent<DamageSource>();
        if (ds != null)
        {
            ds.SetDamage(dmg);
            ds.SetHitCallback(target =>
            {
                StatusEffectReceiver.GetOrAdd(target)?.ApplyFireBurn(burnDuration, burnTickDamage);
            });
        }

        var sr = arrow.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (fireArrowSprite != null) sr.sprite = fireArrowSprite;
            sr.color = Color.white;
        }

        var tr = arrow.GetComponent<TrailRenderer>();
        if (tr != null)
        {
            tr.startColor = new Color(1f, 0.72f, 0.22f, 1f);
            tr.endColor = new Color(1f, 0.18f, 0.05f, 0f);
        }

        arrow.AddComponent<BurningArrowTrailEmitter>();
    }

    private IEnumerator FadeAndDestroySpriteRoutine(GameObject go, SpriteRenderer sr, float duration, float targetScale)
    {
        float t = 0f;
        Vector3 initScale = go.transform.localScale;
        Color initCol = sr.color;
        while (t < duration && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            go.transform.localScale = Vector3.Lerp(initScale, initScale * targetScale, p);
            sr.color = new Color(initCol.r, initCol.g, initCol.b, initCol.a * (1f - p * p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void EmitBowSkillParticles(Vector3 origin, int count, bool isFire)
    {
        ParticleSystem ps = isFire ? bowFireParticles : bowWindParticles;
        if (ps == null)
        {
            ps = ParticleVfxFactory.CreateConfiguredParticleSystem(
                isFire ? "BowFireSkillParticles" : "BowWindSkillParticles",
                null,
                isFire ? ParticleShapeKind.FlameWisp : ParticleShapeKind.SharpSpark,
                19
            );
            if (isFire) bowFireParticles = ps;
            else bowWindParticles = ps;
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = isFire ? Random.Range(2.2f, 5.8f) : Random.Range(1.4f, 3.6f);
            ep.position = origin + new Vector3(dir.x * 0.2f, dir.y * 0.2f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + (isFire ? 0.8f : 0.2f), 0f);
            ep.startSize = isFire ? Random.Range(0.24f, 0.48f) : Random.Range(0.16f, 0.30f);
            ep.startLifetime = isFire ? Random.Range(0.28f, 0.56f) : Random.Range(0.20f, 0.42f);
            if (isFire)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(1f, 0.86f, 0.30f, 0.96f)
                    : ((i % 3 == 1) ? new Color(1f, 0.42f, 0.14f, 0.96f) : new Color(0.95f, 0.16f, 0.08f, 0.95f));
            }
            else
            {
                ep.startColor = (i % 2 == 0) ? new Color(0.45f, 1f, 0.65f, 0.95f) : new Color(0.88f, 1f, 0.62f, 0.92f);
            }
            ps.Emit(ep, 1);
        }
    }

    private void UpdateEpicBowTimers()
    {
        if (skillTheme != BowSkillTheme.EpicDemonHour) return;

        if (attackSpeedBoostRemaining > 0f)
        {
            attackSpeedBoostRemaining = Mathf.Max(0f, attackSpeedBoostRemaining - Time.deltaTime);
            if (silverSurgeAuraObj != null)
            {
                float s = 0.95f + 0.08f * Mathf.Sin(Time.time * 9f);
                silverSurgeAuraObj.transform.localScale = new Vector3(s, s * 0.55f, 1f);
            }
            if (attackSpeedBoostRemaining <= 0f)
            {
                ClearSilverSurgeAura();
            }
        }

        if (demonHourRemaining > 0f)
        {
            demonHourRemaining = Mathf.Max(0f, demonHourRemaining - Time.deltaTime);
            demonHourAuraTimer -= Time.deltaTime;
            if (demonHourAuraTimer <= 0f && PlayerController.Instance != null)
            {
                demonHourAuraTimer = 0.12f;
                EmitDemonHourParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.55f, 0f), 3, false);
            }
            if (demonHourRemaining <= 0f)
            {
                PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
                if (PlayerController.Instance != null)
                {
                    EmitDemonHourParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.5f, 0f), 14, true);
                }
            }
        }
    }

    private void ActivateSilverSurge()
    {
        attackSpeedBoostRemaining = Mathf.Max(1f, attackSpeedBoostDuration);
        if (PlayerController.Instance != null)
        {
            BowCombatVfx.PlayEpicSilverSurgeVfx(PlayerController.Instance.transform.position);
            EmitDemonHourParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.5f, 0f), 18, true);
            if (silverSurgeAuraObj == null)
            {
                Sprite pool = Resources.Load<Sprite>("VFX/ShadowPool");
                if (pool != null)
                {
                    silverSurgeAuraObj = new GameObject("SilverSurgeAuraVFX");
                    silverSurgeAuraObj.transform.SetParent(PlayerController.Instance.transform, false);
                    silverSurgeAuraObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                    silverSurgeAuraObj.transform.localScale = new Vector3(0.95f, 0.52f, 1f);
                    var sr = silverSurgeAuraObj.AddComponent<SpriteRenderer>();
                    sr.sprite = pool;
                    sr.sortingOrder = 14;
                    sr.color = new Color(0.68f, 0.90f, 1f, 0.85f);
                }
            }
        }
    }

    private void ClearSilverSurgeAura()
    {
        if (silverSurgeAuraObj != null)
        {
            Destroy(silverSurgeAuraObj);
            silverSurgeAuraObj = null;
        }
    }

    private void ActivateDemonHour()
    {
        demonHourRemaining = Mathf.Max(1f, demonHourDuration);
        if (demonHourAnimatorOverride != null)
        {
            PlayerController.Instance?.SetWeaponAnimatorOverride(demonHourAnimatorOverride);
        }
        if (PlayerController.Instance != null)
        {
            BowCombatVfx.PlayEpicDemonHourUltVfx(PlayerController.Instance.transform.position);
            EmitDemonHourParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.55f, 0f), 34, true);
        }
        if (ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(1.05f);
        }
    }

    private void HandleSilverBoltTargetHit(GameObject target, int baseDmg)
    {
        if (target == null) return;
        if (lastSilverBoltTarget != null && lastSilverBoltTarget != target)
        {
            lastSilverBoltTarget.GetComponent<StatusEffectReceiver>()?.ClearSilverBoltStacks();
        }
        lastSilverBoltTarget = target;

        int maxHp = 100;
        var eh = target.GetComponent<EnemyHealth>();
        if (eh != null) maxHp = eh.MaxHealth;
        else
        {
            var dt = target.GetComponent<DummyTarget>();
            if (dt != null) maxHp = dt.MaxHealth;
        }

        int exorciseTrueDmg = Mathf.Max(15, Mathf.RoundToInt(baseDmg * silverBoltTrueDamageMult + maxHp * silverBoltMaxHpPercent));
        var receiver = StatusEffectReceiver.GetOrAdd(target);
        if (receiver == null) return;

        receiver.RegisterSilverBoltHit(IsDemonHourActive, exorciseTrueDmg, exorciseCrossSprite, out bool triggered);
        BowCombatVfx.PlayEpicTargetHitVfx(target.transform.position, triggered, IsDemonHourActive);
        if (triggered)
        {
            EmitDemonHourParticles(target.transform.position + new Vector3(0f, 0.25f, 0f), 18, true);
            if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.45f);
        }
    }

    private void SpawnHeavyShotBlastVfx(Vector2 dir, int stepIdx)
    {
        if (heavyShotBlastSprite == null || arrowSpawnPoint == null) return;
        var go = new GameObject("DemonHourHeavyShotBlastVFX");
        go.transform.position = arrowSpawnPoint.position + (Vector3)(dir.normalized * 0.25f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        float s = 0.85f + stepIdx * 0.12f;
        go.transform.localScale = new Vector3(s, s, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = heavyShotBlastSprite;
        sr.sortingOrder = 19;
        sr.color = new Color(1f, 0.92f, 0.98f, 0.96f);
        StartCoroutine(FadeAndDestroySpriteRoutine(go, sr, 0.22f, 1.45f));
    }

    private void EmitDemonHourParticles(Vector3 origin, int count, bool burstOutward)
    {
        if (demonHourParticles == null)
        {
            demonHourParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "DemonHourParticles",
                null,
                ParticleShapeKind.FlameWisp,
                20
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            if (burstOutward)
            {
                float speed = Random.Range(2.4f, 6.2f);
                ep.position = origin + new Vector3(dir.x * 0.25f, dir.y * 0.2f, 0f);
                ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.2f, 1.2f), 0f);
                ep.startSize = Random.Range(0.24f, 0.50f);
                ep.startLifetime = Random.Range(0.28f, 0.56f);
            }
            else
            {
                ep.position = origin + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.25f, 0.35f), 0f);
                ep.velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(1.0f, 2.4f), 0f);
                ep.startSize = Random.Range(0.20f, 0.38f);
                ep.startLifetime = Random.Range(0.26f, 0.46f);
            }
            ep.startColor = (i % 3 == 0)
                ? new Color(0.98f, 0.20f, 0.48f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.68f, 0.22f, 1.0f, 0.96f) : new Color(0.88f, 0.94f, 1.0f, 0.94f));
            demonHourParticles.Emit(ep, 1);
        }
    }

    private void UpdateLegendaryBowTimers()
    {
        if (skillTheme != BowSkillTheme.LegendaryBloodSoaked) return;

        if (bloodBathCooldownRemaining > 0f && !isBloodBathActive)
        {
            bloodBathCooldownRemaining = Mathf.Max(0f, bloodBathCooldownRemaining - Time.deltaTime);
        }

        if (bloodSoakedRemaining > 0f)
        {
            bloodSoakedRemaining = Mathf.Max(0f, bloodSoakedRemaining - Time.deltaTime);
            if (bloodOminousAuraObj != null)
            {
                bloodOminousAuraObj.SetActive(!isBloodBathActive);
                if (!isBloodBathActive)
                {
                    float pulse = 1.0f + 0.14f * Mathf.Sin(Time.time * 7.5f);
                    bloodOminousAuraObj.transform.localScale = new Vector3(1.55f * pulse, 2.05f * pulse, 1f);
                }
            }
            bloodAuraTimer -= Time.deltaTime;
            if (!isBloodBathActive && bloodAuraTimer <= 0f && PlayerController.Instance != null)
            {
                bloodAuraTimer = 0.06f;
                EmitDarkOminousAura(PlayerController.Instance.transform.position, 5);
            }
            if (bloodSoakedRemaining <= 0f)
            {
                ClearBloodSoakedAura();
                PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
                if (PlayerController.Instance != null)
                {
                    EmitBloodParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.45f, 0f), 16, true);
                }
            }
        }
    }

    private void ActivateMirethSkill()
    {
        if (PlayerHealth.Instance != null)
        {
            int healAmt = Mathf.Max(2, Mathf.CeilToInt(PlayerHealth.Instance.MaxHealth * mirethHealPercent));
            PlayerHealth.Instance.HealAmount(healAmt);
        }

        if (PlayerController.Instance == null) return;
        Vector3 origin = PlayerController.Instance.transform.position;
        BowCombatVfx.PlayLegendaryMirethSkillQVfx(origin);

        if (mirethAuraSprite != null)
        {
            var aura = new GameObject("MirethWeepingBlossomVFX");
            aura.transform.position = origin + new Vector3(0f, 0.25f, 0f);
            aura.transform.localScale = Vector3.one * 0.7f;
            var sr = aura.AddComponent<SpriteRenderer>();
            sr.sprite = mirethAuraSprite;
            sr.sortingOrder = 18;
            sr.color = new Color(0.85f, 1f, 0.88f, 0.96f);
            StartCoroutine(FadeAndDestroySpriteRoutine(aura, sr, 0.65f, 2.35f));
        }

        EmitMirethParticles(origin + new Vector3(0f, 0.45f, 0f), 32);

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, mirethRootRadius);
        var rootedTargets = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            var eh = col.GetComponent<EnemyHealth>();
            var dummy = col.GetComponent<DummyTarget>();
            if (eh == null && dummy == null) continue;
            if (!rootedTargets.Add(col.gameObject)) continue;

            var receiver = StatusEffectReceiver.GetOrAdd(col.gameObject);
            if (receiver != null)
            {
                receiver.ApplyRoot(mirethRootDuration, mirethRootSprite);
            }
            BowCombatVfx.PlayLegendaryMirethRootTargetVfx(col.transform.position);
            EmitMirethParticles(col.transform.position + new Vector3(0f, 0.2f, 0f), 16);
        }

        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.32f);
    }

    private void ActivateBloodSoaked()
    {
        bloodSoakedRemaining = Mathf.Max(1f, bloodSoakedDuration);
        bloodLifestealRemainder = 0f;
        if (bloodSoakedAnimatorOverride != null)
        {
            PlayerController.Instance?.SetWeaponAnimatorOverride(bloodSoakedAnimatorOverride);
        }
        if (PlayerController.Instance != null)
        {
            Vector3 pPos = PlayerController.Instance.transform.position;
            BowCombatVfx.PlayLegendaryBloodSoakedUltVfx(pPos, PlayerController.Instance.GetAimDirection());
            EmitBloodParticles(pPos + new Vector3(0f, 0.55f, 0f), 36, true);
            EmitDarkOminousAura(pPos, 18);
            SpawnBloodSlashArcVfx(PlayerController.Instance.GetAimDirection(), 1.55f);
            EnsureDarkOminousAuraShroud();
        }
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(1.05f);
    }

    private void EnsureDarkOminousAuraShroud()
    {
        if (bloodOminousAuraObj != null || PlayerController.Instance == null) return;
        var playerSr = PlayerController.Instance.GetComponent<SpriteRenderer>();

        if (bloodOminousAuraTex == null)
        {
            int sz = 64;
            bloodOminousAuraTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            bloodOminousAuraTex.filterMode = FilterMode.Bilinear;
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    float falloff = a * a * a;
                    Color c = r < 0.48f
                        ? Color.Lerp(new Color(0.55f, 0.02f, 0.06f, 0.72f * falloff), new Color(0.18f, 0.0f, 0.03f, 0.55f * falloff), r / 0.48f)
                        : new Color(0.06f, 0.0f, 0.02f, 0.45f * falloff);
                    bloodOminousAuraTex.SetPixel(x, y, c);
                }
            }
            bloodOminousAuraTex.Apply();
        }

        Sprite glowSprite = Sprite.Create(bloodOminousAuraTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 48f);
        bloodOminousAuraObj = new GameObject("BloodSoakedOminousAuraVFX");
        bloodOminousAuraObj.transform.SetParent(PlayerController.Instance.transform, false);
        bloodOminousAuraObj.transform.localPosition = new Vector3(0f, 0.48f, 0f);
        bloodOminousAuraObj.transform.localScale = new Vector3(1.55f, 2.05f, 1f);
        var sr = bloodOminousAuraObj.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        if (playerSr != null)
        {
            sr.sortingLayerID = playerSr.sortingLayerID;
            sr.sortingOrder = playerSr.sortingOrder - 1;
        }
        else
        {
            sr.sortingOrder = 0;
        }
        sr.color = Color.white;
    }

    private void ClearBloodSoakedAura()
    {
        if (bloodOminousAuraObj != null)
        {
            Destroy(bloodOminousAuraObj);
            bloodOminousAuraObj = null;
        }
        if (bloodOminousAuraTex != null)
        {
            Destroy(bloodOminousAuraTex);
            bloodOminousAuraTex = null;
        }
    }

    private void EmitDarkOminousAura(Vector3 playerPos, int count)
    {
        var playerSr = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<SpriteRenderer>() : null;
        int behindOrder = playerSr != null ? playerSr.sortingOrder - 1 : 9;
        int frontOrder = playerSr != null ? playerSr.sortingOrder + 1 : 12;

        if (bloodDarkMistPs == null)
        {
            bloodDarkMistPs = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "BloodOminousMistParticles",
                null,
                ParticleShapeKind.SoftGlowOrb,
                behindOrder
            );
            var mr = bloodDarkMistPs.GetComponent<ParticleSystemRenderer>();
            if (mr != null && playerSr != null) mr.sortingLayerID = playerSr.sortingLayerID;
        }

        if (bloodParticles == null)
        {
            bloodParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "BloodSoakedParticles",
                null,
                ParticleShapeKind.FlameWisp,
                frontOrder
            );
            var pr = bloodParticles.GetComponent<ParticleSystemRenderer>();
            if (pr != null && playerSr != null) pr.sortingLayerID = playerSr.sortingLayerID;
        }

        for (int i = 0; i < count; i++)
        {
            // Dark shadowy crimson fog rising around body
            var darkEp = new ParticleSystem.EmitParams();
            float ox = Random.Range(-0.46f, 0.46f);
            float oy = Random.Range(0.02f, 0.68f);
            darkEp.position = playerPos + new Vector3(ox, oy, 0f);
            darkEp.velocity = new Vector3(-ox * 0.45f + Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 2.2f), 0f);
            darkEp.startSize = Random.Range(0.32f, 0.62f);
            darkEp.startLifetime = Random.Range(0.34f, 0.62f);
            darkEp.startColor = (i % 2 == 0)
                ? new Color(0.10f, 0.01f, 0.03f, 0.85f)
                : new Color(0.45f, 0.02f, 0.07f, 0.82f);
            bloodDarkMistPs.Emit(darkEp, 1);

            // Sharp ominous red energy wisps licking upward
            var flameEp = new ParticleSystem.EmitParams();
            float fx = Random.Range(-0.40f, 0.40f);
            float fy = Random.Range(0.06f, 0.85f);
            flameEp.position = playerPos + new Vector3(fx, fy, 0f);
            flameEp.velocity = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(1.4f, 3.0f), 0f);
            flameEp.startSize = Random.Range(0.20f, 0.42f);
            flameEp.startLifetime = Random.Range(0.24f, 0.48f);
            flameEp.startColor = (i % 3 == 0)
                ? new Color(0.88f, 0.04f, 0.12f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.18f, 0.01f, 0.05f, 0.94f) : new Color(1.0f, 0.14f, 0.22f, 0.92f));
            bloodParticles.Emit(flameEp, 1);
        }
    }

    private void SpawnBloodBathPool(Vector3 pos)
    {
        if (activeBloodBathPoolObj != null) Destroy(activeBloodBathPoolObj);
        Sprite pool = (sanguinePoolFrames != null && sanguinePoolFrames.Length > 0 && sanguinePoolFrames[0] != null)
            ? sanguinePoolFrames[0]
            : (bloodPoolSprite != null ? bloodPoolSprite : Resources.Load<Sprite>("VFX/ShadowPool"));
        if (pool == null) return;
        activeBloodBathPoolObj = new GameObject("BloodBathPoolVFX");
        activeBloodBathPoolObj.transform.position = pos + new Vector3(0f, 0.04f, 0f);
        activeBloodBathPoolObj.transform.localScale = new Vector3(1.18f, 1.08f, 1f);
        var sr = activeBloodBathPoolObj.AddComponent<SpriteRenderer>();
        sr.sprite = pool;
        sr.sortingOrder = 17;
        sr.color = Color.white;
    }

    private void OnBloodBathEmerge(Vector3 emergePos)
    {
        BowCombatVfx.PlayLegendaryBloodBathEmergeVfx(emergePos);
        EmitBloodParticles(emergePos + new Vector3(0f, 0.35f, 0f), 34, true);
        if (bloodSlashArcSprite != null)
        {
            var erupt = new GameObject("BloodBathEruptVFX");
            erupt.transform.position = emergePos + new Vector3(0f, 0.25f, 0f);
            erupt.transform.localScale = Vector3.one * 0.95f;
            var sr = erupt.AddComponent<SpriteRenderer>();
            sr.sprite = bloodSlashArcSprite;
            sr.sortingOrder = 20;
            sr.color = new Color(1f, 0.22f, 0.30f, 0.98f);
            StartCoroutine(FadeAndDestroySpriteRoutine(erupt, sr, 0.34f, 1.85f));
        }

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 80;
        int eruptDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * bloodBathEruptDamageMult));
        Collider2D[] hits = Physics2D.OverlapCircleAll(emergePos, bloodBathEruptRadius);
        var affected = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            var eh = col.GetComponent<EnemyHealth>();
            var dummy = col.GetComponent<DummyTarget>();
            if (eh == null && dummy == null) continue;
            if (!affected.Add(col.gameObject)) continue;

            if (eh != null) eh.TakeDamage(eruptDmg);
            else if (dummy != null) dummy.TakeDamage(eruptDmg);
            HandleBloodHitTarget(col.gameObject, eruptDmg);
        }

        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.75f);
    }

    private void HandleBloodHitTarget(GameObject target, int damageDealt)
    {
        if (target == null) return;
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 80;
        int tickDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * bloodCorruptionTickMult));

        StatusEffectReceiver.GetOrAdd(target)?.ApplyBloodCorruption(bloodCorruptionDuration, tickDmg);
        EmitBloodParticles(target.transform.position + new Vector3(0f, 0.25f, 0f), 10, true);

        bloodLifestealRemainder += damageDealt * bloodLifestealFraction;
        if (bloodLifestealRemainder >= 1f)
        {
            int healAmt = Mathf.FloorToInt(bloodLifestealRemainder);
            bloodLifestealRemainder -= healAmt;
            PlayerHealth.Instance?.HealAmount(healAmt);
            if (PlayerController.Instance != null)
            {
                EmitBloodParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.45f, 0f), 6, false);
            }
        }
    }

    private void SpawnBloodSlashArcVfx(Vector2 dir, float scaleMult)
    {
        if (bloodSlashArcSprite == null || arrowSpawnPoint == null) return;
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        var go = new GameObject("BloodSlashArcVFX");
        go.transform.position = arrowSpawnPoint.position + (Vector3)(d * 0.35f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        go.transform.localScale = Vector3.one * scaleMult;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bloodSlashArcSprite;
        sr.sortingOrder = 19;
        sr.color = new Color(1f, 0.85f, 0.90f, 0.98f);
        StartCoroutine(FadeAndDestroySpriteRoutine(go, sr, 0.24f, 1.48f));
    }

    private void EmitBloodParticles(Vector3 origin, int count, bool burstOutward)
    {
        if (bloodParticles == null)
        {
            bloodParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "BloodSoakedParticles",
                null,
                ParticleShapeKind.FlameWisp,
                20
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            if (burstOutward)
            {
                float speed = Random.Range(2.4f, 6.2f);
                ep.position = origin + new Vector3(dir.x * 0.22f, dir.y * 0.18f, 0f);
                ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.2f, 1.3f), 0f);
                ep.startSize = Random.Range(0.24f, 0.50f);
                ep.startLifetime = Random.Range(0.26f, 0.54f);
            }
            else
            {
                ep.position = origin + new Vector3(Random.Range(-0.42f, 0.42f), Random.Range(-0.22f, 0.36f), 0f);
                ep.velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.9f, 2.3f), 0f);
                ep.startSize = Random.Range(0.20f, 0.38f);
                ep.startLifetime = Random.Range(0.24f, 0.44f);
            }
            ep.startColor = (i % 3 == 0)
                ? new Color(0.96f, 0.08f, 0.18f, 0.98f)
                : ((i % 3 == 1) ? new Color(0.55f, 0.02f, 0.10f, 0.96f) : new Color(1f, 0.72f, 0.78f, 0.95f));
            bloodParticles.Emit(ep, 1);
        }
    }

    private void EmitMirethParticles(Vector3 origin, int count)
    {
        if (mirethParticles == null)
        {
            mirethParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "MirethRootParticles",
                null,
                ParticleShapeKind.SoftGlowOrb,
                19
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = Random.Range(1.5f, 4.2f);
            ep.position = origin + new Vector3(dir.x * 0.25f, dir.y * 0.2f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.4f, 1.4f), 0f);
            ep.startSize = Random.Range(0.20f, 0.42f);
            ep.startLifetime = Random.Range(0.32f, 0.62f);
            ep.startColor = (i % 3 == 0)
                ? new Color(0.34f, 0.96f, 0.56f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.98f, 0.88f, 0.42f, 0.94f) : new Color(0.98f, 0.44f, 0.64f, 0.92f));
            mirethParticles.Emit(ep, 1);
        }
    }
}

public class BurningArrowTrailEmitter : MonoBehaviour
{
    private ParticleSystem flamePs;
    private float emitTimer = 0f;

    private void Start()
    {
        flamePs = ParticleVfxFactory.CreateConfiguredParticleSystem(
            "BurningArrowFlameTrail",
            null,
            ParticleShapeKind.FlameWisp,
            18
        );
    }

    private void Update()
    {
        if (flamePs == null) return;
        emitTimer -= Time.deltaTime;
        if (emitTimer <= 0f)
        {
            emitTimer = 0.025f;
            var ep = new ParticleSystem.EmitParams();
            ep.position = transform.position + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.12f, 0.12f), 0f);
            ep.velocity = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.6f, 1.5f), 0f);
            ep.startSize = Random.Range(0.22f, 0.38f);
            ep.startLifetime = Random.Range(0.22f, 0.40f);
            ep.startColor = Random.value > 0.4f ? new Color(1f, 0.46f, 0.14f, 0.95f) : new Color(1f, 0.86f, 0.28f, 0.95f);
            flamePs.Emit(ep, 1);
        }
    }

    private void OnDestroy()
    {
        if (flamePs != null) Destroy(flamePs.gameObject, 0.5f);
    }
}
