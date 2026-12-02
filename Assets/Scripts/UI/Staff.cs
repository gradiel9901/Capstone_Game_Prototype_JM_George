using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum StaffSkillTheme
{
    BasicStaff = 0,
    EpicCosmic = 1,
    LegendaryNecromancy = 2
}

public class Staff : MonoBehaviour, IWeapon, ISkillWeapon
{
    [Header("Weapon Settings")]
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private GameObject magicLaser;
    [SerializeField] private GameObject arcaneBoltPrefab;
    [SerializeField] private GameObject hit3SpellPrefab;
    [SerializeField] private GameObject hit4SpellPrefab;
    [SerializeField] private GameObject hit5SpellPrefab;
    [SerializeField] private Transform magicLaserSpawnPoint;
    [SerializeField] private RuntimeAnimatorController playerAnimatorOverride;

    [Header("Weapon Skills (Q & E)")]
    [SerializeField] private bool enableSkills = false;
    [SerializeField] private StaffSkillTheme skillTheme = StaffSkillTheme.BasicStaff;
    [SerializeField] private float normalAttackEnergyGain = 6f;
    [SerializeField] private Sprite skillQIcon;
    [SerializeField] private Sprite skillEIcon;
    [SerializeField] private Sprite manaShieldBubbleSprite;
    [SerializeField] private Sprite riftPortalSprite;
    [SerializeField] private float manaShieldCooldown = 2f;
    [SerializeField] private float manaShieldToggleOnEnergyGain = 6f;
    [SerializeField] private float manaShieldEnergyPerDamage = 10f;
    [SerializeField] private float riftShiftCooldown = 5f;
    [SerializeField] private float riftShiftEnergyCost = 30f;
    [SerializeField] private float riftShiftDistance = 3.6f;

    [Header("Epic Staff: Shooting Stars (Q) & Extinction (E)")]
    [SerializeField] private float shootingStarsDuration = 3.0f;
    [SerializeField] private float shootingStarsRadius = 2.6f;
    [SerializeField] private float shootingStarsTickInterval = 0.33f;
    [SerializeField] private float shootingStarDamageMult = 1.25f;
    [SerializeField] private Sprite shootingStarZoneSprite;
    [SerializeField] private Sprite shootingStarStreakSprite;
    [SerializeField] private float extinctionRadius = 4.8f;
    [SerializeField] private float extinctionDamageMult = 8.5f;
    [SerializeField] private Sprite extinctionAsteroidSprite;
    [SerializeField] private Sprite extinctionShockwaveSprite;
    [SerializeField] private Sprite extinctionCraterSprite;

    [Header("Legendary Staff: Skeleton Armor (Q) & Necromancy (E)")]
    [SerializeField] private float skeletonArmorDuration = 10f;
    [SerializeField] private float maxEnergyCapacity = 1000f;
    [SerializeField] private Sprite skeletonArmorCageSprite;
    [SerializeField] private Sprite necromancyAriseCircleSprite;
    [SerializeField] private Sprite necromancyShadowPillarSprite;
    [SerializeField] private Sprite shadowPoolSprite;
    [SerializeField] private Sprite shadowBoltSprite;
    [SerializeField] private Material soloLevelingShadowMaterial;

    [Header("Custom Particle & Color Overrides (Optional)")]
    [SerializeField] private ParticleSystem castBurstParticles;
    [SerializeField] private ParticleSystem secondaryCastParticles;
    [SerializeField] private int[] comboParticleBurstCounts = { 10, 14, 22, 30, 52 };
    [SerializeField] private Color reticleEnemyColor = new Color(0.45f, 0.92f, 1f, 0.92f);
    [SerializeField] private Color boltPrimaryTint = new Color(0.45f, 0.92f, 1f, 1f);
    [SerializeField] private Color boltSecondaryTint = new Color(0.58f, 0.65f, 1f, 1f);
    [SerializeField] private Color hit3Tint = new Color(0.62f, 0.90f, 1f, 1f);
    [SerializeField] private Color hit4Tint = new Color(0.86f, 0.68f, 1f, 1f);
    [SerializeField] private Color hit5Tint = Color.white;
    [SerializeField] private Color hit5WingTint = new Color(1f, 0.90f, 0.42f, 1f);
    [SerializeField] private Color customTrailFallbackColor = new Color(1f, 0.88f, 0.42f, 1f);
    [SerializeField] private Color castParticleColorA = new Color(0.45f, 0.94f, 1f, 1f);
    [SerializeField] private Color castParticleColorB = new Color(0.85f, 0.98f, 1f, 1f);
    [SerializeField] private Color castParticleFinisherColor = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color secondaryParticleColorA = new Color(0.95f, 0.22f, 0.72f, 1f);
    [SerializeField] private Color secondaryParticleColorB = new Color(0.55f, 0.14f, 0.92f, 1f);
    [SerializeField] private float[] hit2CustomAngles;
    [SerializeField] private float[] hit3CustomAngles;
    [SerializeField] private float[] hit5WingAngles;

    [Header("Hybrid Melee + Ranged Cleave (Optional)")]
    [SerializeField] private bool enableMeleeCleave = false;
    [SerializeField] private bool[] comboStepMeleeEnabled;
    [SerializeField] private bool[] comboStepRangedEnabled;
    [SerializeField] private float meleeDamageMultiplier = 0.85f;
    [SerializeField] private float[] comboMeleeColliderScales = { 1.35f, 1.45f, 1.60f, 1.80f, 2.05f };
    [SerializeField] private float[] comboMeleeDurations = { 0.14f, 0.15f, 0.16f, 0.18f, 0.22f };
    [SerializeField] private float[] comboLungeSpeeds;
    [SerializeField] private float[] comboLungeDurations;

    [Header("5-Hit Staff Combo Settings")]
    [SerializeField] private float comboResetWindow = 1.45f;
    [SerializeField] private float[] comboDamageMultipliers = { 1.0f, 1.25f, 1.55f, 2.0f, 3.0f };
    [SerializeField] private float[] comboCooldowns = { 0.36f, 0.40f, 0.50f, 0.62f, 0.85f };
    [SerializeField] private float[] comboReleaseDelays = { 0.07f, 0.07f, 0.09f, 0.12f, 0.15f };
    [SerializeField] private float[] comboBeamRanges = { 9.0f, 10.0f, 6.2f, 7.5f, 9.5f };
    [SerializeField] private float[] comboBeamWidthScales = { 0.85f, 0.95f, 1.15f, 1.45f, 1.50f };
    [SerializeField] private float[] comboShakeForces = { 0.05f, 0.12f, 0.25f, 0.55f, 1.35f };

    [Header("Auto-Aim Settings")]
    [SerializeField] private bool autoAimEnabled = true;
    [SerializeField] private float targetSearchRadius = 8f; // How far the staff looks for targets
    [SerializeField] private float targetRefreshRate = 0.05f;
    [SerializeField] private bool showTargetIndicator = true;

    private Animator myAnimator;
    private SpriteRenderer mySpriteRenderer;
    private Coroutine castRoutine;
    private Coroutine meleeRoutine;
    private Transform weaponCollider;
    private DamageSource meleeDamageSource;
    private Transform currentTarget;
    private WeaponAutoAim.TargetKind currentTargetKind = WeaponAutoAim.TargetKind.None;
    private float targetRefreshTimer = 0f;

    private int currentComboIndex = 0;
    private int lastAttackStepIndex = 0;
    private float lastAttackTime = -999f;

    private bool manaShieldOn = false;
    private GameObject manaShieldBubbleObj;
    private float skeletonArmorRemaining = 0f;
    private float skeletonArmorVfxPulseTimer = 0f;
    private GameObject skeletonArmorCageObj;
    private GameObject extinctionEclipseObj;
    private ParticleSystem staffSkillParticles;
    private GameObject staffTipGlowObj;
    private SpriteRenderer staffTipGlowSr;
    private float castFlareTimer = 0f;

    public int CurrentComboStep => lastAttackStepIndex + 1;
    public Transform CurrentTarget => currentTarget;
    public WeaponAutoAim.TargetKind CurrentTargetKind => currentTargetKind;
    public float NormalAttackEnergyGain => normalAttackEnergyGain;
    public bool IsLegendaryNecromancyStaff => skillTheme == StaffSkillTheme.LegendaryNecromancy;
    public float MaxEnergyCapacity => skillTheme == StaffSkillTheme.LegendaryNecromancy ? maxEnergyCapacity : 0f;
    // Necromancy keeps the circular HUD progress bar bound to stored Ultimate Energy (0..1000), never draining as a timer.
    public float UltimateActiveRemaining => 0f;
    public float UltimateActiveDuration => 1f;
    public string UltimateActiveLabel => "";
    public bool IsSkillQActive => skillTheme == StaffSkillTheme.LegendaryNecromancy ? skeletonArmorRemaining > 0f : manaShieldOn;

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
        mySpriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        InitializeMeleeSetup();
        PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            var mgr = ShadowArmyManager.EnsureInstance();
            mgr.ConfigureAssets(soloLevelingShadowMaterial, necromancyShadowPillarSprite, shadowPoolSprite, shadowBoltSprite);
        }
    }

    private void Start()
    {
        InitializeMeleeSetup();
        PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            var mgr = ShadowArmyManager.EnsureInstance();
            mgr.ConfigureAssets(soloLevelingShadowMaterial, necromancyShadowPillarSprite, shadowPoolSprite, shadowBoltSprite);
        }
    }

    private void InitializeMeleeSetup()
    {
        if (!enableMeleeCleave || PlayerController.Instance == null) return;
        weaponCollider = PlayerController.Instance.GetWeaponCollider();
        if (weaponCollider != null)
        {
            meleeDamageSource = weaponCollider.GetComponent<DamageSource>();
            weaponCollider.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        currentTarget = null;
        WeaponAutoAim.HideIndicatorFor(this);

        if (castRoutine != null)
        {
            StopCoroutine(castRoutine);
            castRoutine = null;
        }
        if (meleeRoutine != null)
        {
            StopCoroutine(meleeRoutine);
            meleeRoutine = null;
        }
        if (enableMeleeCleave && weaponCollider != null)
        {
            weaponCollider.gameObject.SetActive(false);
            weaponCollider.localScale = Vector3.one;
            meleeDamageSource?.ResetDamageToWeaponDefault();
        }
        SetManaShield(false);
        SetSkeletonArmor(false);
        if (extinctionEclipseObj != null)
        {
            Destroy(extinctionEclipseObj);
            extinctionEclipseObj = null;
        }
        if (staffTipGlowObj != null)
        {
            Destroy(staffTipGlowObj);
            staffTipGlowObj = null;
            staffTipGlowSr = null;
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
        AutoTargetClosestEnemy(false);
        UpdateTargetIndicator();
        UpdateSkeletonArmor();
        FacePlayerDirection();
        UpdateManaShieldVisual();
        UpdateStaffTipGlow();
    }

    private void UpdateStaffTipGlow()
    {
        if (staffTipGlowObj == null)
        {
            Transform anchor = magicLaserSpawnPoint != null ? magicLaserSpawnPoint : transform;
            staffTipGlowObj = new GameObject("StaffTipAmbientGlow");
            staffTipGlowObj.transform.SetParent(anchor, false);
            staffTipGlowObj.transform.localPosition = Vector3.zero;
            staffTipGlowSr = staffTipGlowObj.AddComponent<SpriteRenderer>();
            staffTipGlowSr.sprite = MagicCastVfx.GetProceduralOrbSprite();
            staffTipGlowSr.sortingOrder = 16;
        }

        if (castFlareTimer > 0f) castFlareTimer = Mathf.Max(0f, castFlareTimer - Time.deltaTime);
        float flare = castFlareTimer > 0f ? (castFlareTimer / 0.25f) : 0f;
        float breath = 0.28f + 0.06f * Mathf.Sin(Time.time * 5.2f) + flare * 0.48f;
        staffTipGlowObj.transform.localScale = Vector3.one * breath;

        Color baseCol = skillTheme switch
        {
            StaffSkillTheme.EpicCosmic => new Color(1f, 0.78f, 0.42f, 0.55f),
            StaffSkillTheme.LegendaryNecromancy => new Color(0.68f, 0.24f, 1f, 0.62f),
            _ => new Color(0.45f, 0.94f, 1f, 0.55f)
        };
        if (staffTipGlowSr != null)
        {
            staffTipGlowSr.color = Color.Lerp(baseCol, Color.white, flare * 0.65f);
        }
    }

    public float GetLastAttackCooldown()
    {
        if (comboCooldowns == null || comboCooldowns.Length == 0)
        {
            return weaponInfo != null ? weaponInfo.weaponCooldown : 0.6f;
        }
        int idx = Mathf.Clamp(lastAttackStepIndex, 0, comboCooldowns.Length - 1);
        return comboCooldowns[idx];
    }

    public void Attack()
    {
        if (Time.time - lastAttackTime > comboResetWindow)
        {
            currentComboIndex = 0;
        }

        int stepIdx = currentComboIndex;
        lastAttackStepIndex = stepIdx;
        lastAttackTime = Time.time;
        currentComboIndex = (currentComboIndex + 1) % 5;

        AutoTargetClosestEnemy(true);
        Vector2 dir = GetPlayerToTargetOrAimDirection();
        RotateWeapon(dir);
        PlayerController.Instance?.TriggerAttackAnimation(stepIdx + 1, dir);
        PlayCastAnticipationVfx(stepIdx);

        if (enableMeleeCleave && comboLungeSpeeds != null && stepIdx < comboLungeSpeeds.Length)
        {
            float lungeSpd = comboLungeSpeeds[stepIdx];
            float lungeDur = (comboLungeDurations != null && stepIdx < comboLungeDurations.Length) ? comboLungeDurations[stepIdx] : 0.11f;
            if (lungeSpd != 0f && lungeDur > 0f)
            {
                Vector2 lungeDir = lungeSpd > 0f ? dir : -dir;
                PlayerController.Instance?.ApplyAttackLunge(Mathf.Abs(lungeSpd), lungeDur, lungeDir);
            }
        }
        else if (stepIdx == 3)
        {
            // Hits 4 & 5 step back slightly from heavy arcane surge recoil
            PlayerController.Instance?.ApplyAttackLunge(3.8f, 0.11f, -dir);
        }
        else if (stepIdx == 4)
        {
            PlayerController.Instance?.ApplyAttackLunge(4.5f, 0.13f, -dir);
        }

        float delay = stepIdx < comboReleaseDelays.Length ? comboReleaseDelays[stepIdx] : 0.08f;
        if (castRoutine != null) StopCoroutine(castRoutine);
        castRoutine = StartCoroutine(FireComboSpellRoutine(stepIdx, currentTarget, dir, delay));
    }

    private bool IsMeleeEnabledForStep(int stepIdx)
    {
        if (comboStepMeleeEnabled != null && comboStepMeleeEnabled.Length > 0)
        {
            return stepIdx >= 0 && stepIdx < comboStepMeleeEnabled.Length && comboStepMeleeEnabled[stepIdx];
        }
        return enableMeleeCleave;
    }

    private bool IsRangedEnabledForStep(int stepIdx)
    {
        if (comboStepRangedEnabled != null && comboStepRangedEnabled.Length > 0)
        {
            return stepIdx >= 0 && stepIdx < comboStepRangedEnabled.Length && comboStepRangedEnabled[stepIdx];
        }
        return true;
    }

    private IEnumerator FireComboSpellRoutine(int stepIdx, Transform lockedTarget, Vector2 fallbackDir, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Transform target = lockedTarget;
        if (autoAimEnabled && !WeaponAutoAim.IsValidTarget(target))
        {
            AutoTargetClosestEnemy(true);
            target = currentTarget;
        }

        Vector3 spawnPos = magicLaserSpawnPoint != null ? magicLaserSpawnPoint.position : transform.position;
        Vector2 fireDir = fallbackDir;
        if (autoAimEnabled && WeaponAutoAim.IsValidTarget(target))
        {
            Vector2 targetPoint = WeaponAutoAim.GetTargetAimPoint(target);
            Vector2 delta = targetPoint - (Vector2)spawnPos;
            if (delta.sqrMagnitude > 0.01f) fireDir = delta.normalized;
            else fireDir = GetPlayerToTargetOrAimDirection();
        }

        RotateWeapon(fireDir);
        TriggerMeleeCleaveWindow(stepIdx, fireDir);
        SpawnBeamsForStep(stepIdx, fireDir);
        castRoutine = null;
    }

    private void TriggerMeleeCleaveWindow(int stepIdx, Vector2 fireDir)
    {
        if (!IsMeleeEnabledForStep(stepIdx)) return;
        if (weaponCollider == null) InitializeMeleeSetup();
        if (weaponCollider == null) return;

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 15;
        float dmgMult = stepIdx < comboDamageMultipliers.Length ? comboDamageMultipliers[stepIdx] : 1f;
        int meleeDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * dmgMult * meleeDamageMultiplier));
        meleeDamageSource?.SetDamage(meleeDmg);

        float colScale = (comboMeleeColliderScales != null && stepIdx < comboMeleeColliderScales.Length)
            ? comboMeleeColliderScales[stepIdx]
            : 1.45f;
        float dur = (comboMeleeDurations != null && stepIdx < comboMeleeDurations.Length)
            ? comboMeleeDurations[stepIdx]
            : 0.15f;

        if (meleeRoutine != null) StopCoroutine(meleeRoutine);
        meleeRoutine = StartCoroutine(MeleeColliderWindowRoutine(colScale, dur, fireDir));
    }

    private IEnumerator MeleeColliderWindowRoutine(float colScale, float duration, Vector2 dir)
    {
        if (weaponCollider == null) yield break;
        RotateWeapon(dir);
        weaponCollider.localScale = Vector3.one * colScale;
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        if (weaponCollider != null)
        {
            weaponCollider.gameObject.SetActive(false);
            weaponCollider.localScale = Vector3.one;
        }
        meleeRoutine = null;
    }

    // Legacy AnimationEvent hook retained for safety if called by older clips
    public void SpawnStaffProjectileAnimEvent()
    {
        AutoTargetClosestEnemy(true);
        Vector2 dir = GetPlayerToTargetOrAimDirection();
        SpawnBeamsForStep(lastAttackStepIndex, dir);
    }

    private void PlayCastAnticipationVfx(int stepIdx)
    {
        castFlareTimer = 0.25f;
        Vector3 tipPos = magicLaserSpawnPoint != null ? magicLaserSpawnPoint.position : transform.position;
        Color sigilCol = skillTheme switch
        {
            StaffSkillTheme.EpicCosmic => new Color(0.86f, 0.54f, 1f, 0.92f),
            StaffSkillTheme.LegendaryNecromancy => new Color(0.64f, 0.22f, 1f, 0.95f),
            _ => new Color(0.45f, 0.94f, 1f, 0.92f)
        };
        float tipScale = 0.55f + stepIdx * 0.14f;
        MagicCastVfx.SpawnCastSigil(tipPos, tipScale, sigilCol, 0.22f + stepIdx * 0.03f, 21);

        // Heavy spell steps (3, 4, 5) summon a glowing casting circle beneath Vael's feet
        if (stepIdx >= 2 && PlayerController.Instance != null)
        {
            Vector3 feetPos = PlayerController.Instance.transform.position + new Vector3(0f, -0.15f, 0f);
            Sprite customCircle = skillTheme == StaffSkillTheme.LegendaryNecromancy
                ? necromancyAriseCircleSprite
                : (skillTheme == StaffSkillTheme.EpicCosmic ? shootingStarZoneSprite : null);
            float feetScale = stepIdx == 4 ? 1.55f : 1.15f;
            MagicCastVfx.SpawnCastSigil(feetPos, feetScale, sigilCol, 0.34f, 6, customCircle);
        }
    }

    private Sprite GetSpriteFromPrefab(GameObject prefab)
    {
        if (prefab == null) return null;
        var sr = prefab.GetComponent<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    private Vector2 GetSpellTargetPoint(Vector3 spawnPos, Vector2 dir, float fallbackDist)
    {
        if (autoAimEnabled && WeaponAutoAim.IsValidTarget(currentTarget))
        {
            return WeaponAutoAim.GetTargetAimPoint(currentTarget);
        }
        return (Vector2)spawnPos + dir.normalized * fallbackDist;
    }

    public void SpawnBeamsForStep(int stepIdx, Vector2 dir)
    {
        Vector3 spawnPos = magicLaserSpawnPoint != null ? magicLaserSpawnPoint.position : transform.position;
        Vector2 safeDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 10;
        float dmgMult = stepIdx < comboDamageMultipliers.Length ? comboDamageMultipliers[stepIdx] : 1f;
        int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * dmgMult));

        float defaultRange = weaponInfo != null ? weaponInfo.weaponRange : 6f;
        float range = stepIdx < comboBeamRanges.Length ? comboBeamRanges[stepIdx] : defaultRange;
        float widthScale = stepIdx < comboBeamWidthScales.Length ? comboBeamWidthScales[stepIdx] : 1f;
        float shake = stepIdx < comboShakeForces.Length ? comboShakeForces[stepIdx] : 0f;

        switch (skillTheme)
        {
            case StaffSkillTheme.EpicCosmic:
                CastEpicCosmicStep(stepIdx, spawnPos, safeDir, dmg, range, widthScale);
                break;
            case StaffSkillTheme.LegendaryNecromancy:
                CastLegendaryNecromancyStep(stepIdx, spawnPos, safeDir, dmg, range, widthScale);
                break;
            default:
                CastBasicArcaneStep(stepIdx, spawnPos, safeDir, dmg, range, widthScale);
                break;
        }

        Vector3 ownerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        Vector2 vfxTarget = GetSpellTargetPoint(spawnPos, safeDir, Mathf.Min(range, 5.4f));
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
            StaffCombatVfx.PlayLegendaryNecroStep(stepIdx, spawnPos, ownerPos, vfxTarget, safeDir);
        else if (skillTheme == StaffSkillTheme.EpicCosmic)
            StaffCombatVfx.PlayEpicCosmicStep(stepIdx, spawnPos, ownerPos, vfxTarget, safeDir);
        else
            StaffCombatVfx.PlayBasicCastStep(stepIdx, spawnPos, vfxTarget, safeDir);

        EmitCastParticles(stepIdx, spawnPos, safeDir);

        if (shake > 0f && ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(shake);
        }
    }

    /// <summary>
    /// BASIC STAFF (Arcane Mage):
    /// 1: Curving Homing Arcane Orb | 2: Double-Helix Spiral Orbs | 3: Instant Arcane Pulse Beam
    /// 4: Targeted Ground Rune Nova | 5: 3-Orb Orbit Barrage + Grand Convergence Beam
    /// </summary>
    private void CastBasicArcaneStep(int stepIdx, Vector3 spawnPos, Vector2 dir, int dmg, float range, float widthScale)
    {
        Sprite orbSprite = GetSpriteFromPrefab(arcaneBoltPrefab);
        Color cyan = new Color(0.42f, 0.94f, 1f, 1f);
        Color indigo = new Color(0.56f, 0.62f, 1f, 1f);
        Color gold = new Color(1f, 0.92f, 0.48f, 1f);
        Transform owner = PlayerController.Instance != null ? PlayerController.Instance.transform : transform;

        switch (stepIdx)
        {
            case 0:
                // Hit 1: Curving Homing Arcane Orb
                MagicSpellProjectile.Spawn(
                    orbSprite, spawnPos, dir, MagicFlightMode.HomingCurve,
                    dmg, 15.5f, range + 2f, 0.95f, cyan, Color.white,
                    false, currentTarget, owner, 1f, 0.45f, 0f, 0f, 0.75f, ParticleShapeKind.SoftGlowOrb);
                break;

            case 1:
                // Hit 2: Double-Helix Intertwined Arcane Orbs
                int twinDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.65f));
                MagicSpellProjectile.Spawn(
                    orbSprite, spawnPos, dir, MagicFlightMode.SineHelix,
                    twinDmg, 15f, range + 2.5f, 0.88f, cyan, indigo,
                    false, currentTarget, owner, 1f, 0f, 0f, 0f, 0.55f, ParticleShapeKind.SoftGlowOrb);
                MagicSpellProjectile.Spawn(
                    orbSprite, spawnPos, dir, MagicFlightMode.SineHelix,
                    twinDmg, 15f, range + 2.5f, 0.88f, indigo, Color.white,
                    false, currentTarget, owner, -1f, 0f, 0f, 0f, 0.55f, ParticleShapeKind.SoftGlowOrb);
                break;

            case 2:
                // Hit 3: Instant Piercing Arcane Pulse Beam
                MagicCastVfx.SpawnMagicBeam(
                    spawnPos, dir, range + 2.2f, 0.95f * widthScale, dmg,
                    cyan, Color.white, 0.28f, ParticleShapeKind.SharpSpark);
                break;

            case 3:
                // Hit 4: Targeted Arcane Ground Rune Detonation
                Vector2 targetPos = GetSpellTargetPoint(spawnPos, dir, Mathf.Min(range, 5.2f));
                MagicCastVfx.SpawnGroundRuneDetonation(
                    targetPos, 2.25f, 0.14f, dmg,
                    indigo, cyan, null, false, 0f, ParticleShapeKind.SharpSpark);
                break;

            default:
                // Hit 5: 3 Orbiting Arcane Orbs + Wide Golden-Cyan Convergence Beam
                int orbDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.42f));
                for (int i = 0; i < 3; i++)
                {
                    float startAng = i * 120f;
                    MagicSpellProjectile.Spawn(
                        orbSprite, spawnPos, dir, MagicFlightMode.OrbitThenLaunch,
                        orbDmg, 18.5f, range + 4f, 0.92f, i == 1 ? gold : cyan, Color.white,
                        true, currentTarget, owner, i % 2 == 0 ? 1f : -1f, 0.35f, startAng, 0.14f + i * 0.05f, 0.85f, ParticleShapeKind.SoftGlowOrb);
                }
                MagicCastVfx.SpawnMagicBeam(
                    spawnPos, dir, range + 3.5f, 1.45f * widthScale, dmg,
                    gold, cyan, 0.36f, ParticleShapeKind.SharpSpark);
                break;
        }
    }

    /// <summary>
    /// EPIC STAFF (Cosmic / Astral Mage):
    /// 1: Curving Astral Comet | 2: Orbital Twin Stars | 3: Sky-Drop Starfall Lance
    /// 4: Nebula Singularity (Gravity Well) | 5: Supernova Constellation (3 Starfalls + Cosmic Beam)
    /// </summary>
    private void CastEpicCosmicStep(int stepIdx, Vector3 spawnPos, Vector2 dir, int dmg, float range, float widthScale)
    {
        Sprite starSprite = GetSpriteFromPrefab(arcaneBoltPrefab);
        Sprite vortexSprite = GetSpriteFromPrefab(hit4SpellPrefab);
        Color starGold = new Color(1f, 0.88f, 0.46f, 1f);
        Color cosmicViolet = new Color(0.76f, 0.42f, 1f, 1f);
        Color nebulaPink = new Color(1f, 0.34f, 0.72f, 1f);
        Transform owner = PlayerController.Instance != null ? PlayerController.Instance.transform : transform;

        switch (stepIdx)
        {
            case 0:
                // Hit 1: Sweeping Astral Comet
                MagicSpellProjectile.Spawn(
                    starSprite, spawnPos, dir, MagicFlightMode.HomingCurve,
                    dmg, 16f, range + 2.5f, 1.05f, starGold, cosmicViolet,
                    false, currentTarget, owner, -1f, 0.55f, 0f, 0f, 0.95f, ParticleShapeKind.SharpSpark);
                break;

            case 1:
                // Hit 2: Orbital Twin Stars that circle Vael then streak out
                int twinDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.68f));
                MagicSpellProjectile.Spawn(
                    starSprite, spawnPos, dir, MagicFlightMode.OrbitThenLaunch,
                    twinDmg, 17.5f, range + 3f, 0.98f, starGold, nebulaPink,
                    false, currentTarget, owner, 1f, 0.35f, 0f, 0.16f, 0.8f, ParticleShapeKind.SharpSpark);
                MagicSpellProjectile.Spawn(
                    starSprite, spawnPos, dir, MagicFlightMode.OrbitThenLaunch,
                    twinDmg, 17.5f, range + 3f, 0.98f, cosmicViolet, Color.white,
                    false, currentTarget, owner, -1f, 0.35f, 180f, 0.20f, 0.8f, ParticleShapeKind.SharpSpark);
                break;

            case 2:
                // Hit 3: Diagonal Sky-Drop Starfall Lance onto target
                Vector2 starPos = GetSpellTargetPoint(spawnPos, dir, Mathf.Min(range, 5.5f));
                MagicCastVfx.SpawnSkyStarfall(
                    starPos, 2.2f, dmg, shootingStarStreakSprite, shootingStarZoneSprite, starGold, 0f);
                break;

            case 3:
                // Hit 4: Nebula Singularity (Slow spinning Gravity Well pulling enemies inward)
                MagicSpellProjectile.Spawn(
                    vortexSprite != null ? vortexSprite : starSprite, spawnPos, dir, MagicFlightMode.GravityVortex,
                    dmg, 8.2f, range + 1.5f, 1.35f, cosmicViolet, nebulaPink,
                    true, currentTarget, owner, 1f, 0f, 0f, 0f, 2.6f, ParticleShapeKind.FlameWisp);
                break;

            default:
                // Hit 5: Supernova Constellation — 3 rapid sky-drop stars in a triangle + Cosmic Beam
                Vector2 center = GetSpellTargetPoint(spawnPos, dir, Mathf.Min(range, 5.8f));
                int starDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.55f));
                Vector2[] offsets =
                {
                    new Vector2(-1.15f, 0.65f),
                    new Vector2(1.15f, 0.65f),
                    new Vector2(0f, -0.35f)
                };
                for (int i = 0; i < offsets.Length; i++)
                {
                    MagicCastVfx.SpawnSkyStarfall(
                        center + offsets[i], 2.1f, starDmg, shootingStarStreakSprite, shootingStarZoneSprite,
                        i == 2 ? nebulaPink : starGold, i * 0.08f);
                }
                MagicCastVfx.SpawnMagicBeam(
                    spawnPos, dir, range + 3.8f, 1.55f * widthScale, dmg,
                    nebulaPink, starGold, 0.38f, ParticleShapeKind.SharpSpark);
                break;
        }
    }

    /// <summary>
    /// LEGENDARY STAFF (Shadow Monarch / Necromancer Scythe-Staff):
    /// 1: Scythe Cleave + Crescent Shadow Wave + Homing Soul Wisp
    /// 2: Reverse Cleave + Twin Abyssal Pincer Fangs
    /// 3: Creeping Shadow Spike Fissure (3 Sequential Erupting Shadow Pillars)
    /// 4: Soul Siphon Sigil (Cursed Ground Nova + Pull + Bonus Necromancy Energy)
    /// 5: Monarch's Abyssal Judgment (Heavy Cleave + 4-Pillar Diamond + Abyssal Beam)
    /// </summary>
    private void CastLegendaryNecromancyStep(int stepIdx, Vector3 spawnPos, Vector2 dir, int dmg, float range, float widthScale)
    {
        Sprite wispSprite = shadowBoltSprite != null ? shadowBoltSprite : GetSpriteFromPrefab(arcaneBoltPrefab);
        Color abyssViolet = new Color(0.62f, 0.22f, 1f, 1f);
        Color monarchBlue = new Color(0.24f, 0.68f, 1f, 1f);
        Color crimsonCore = new Color(1f, 0.28f, 0.56f, 1f);
        Transform owner = PlayerController.Instance != null ? PlayerController.Instance.transform : transform;
        Vector3 playerPos = owner.position + new Vector3(0f, 0.45f, 0f);

        switch (stepIdx)
        {
            case 0:
                // Hit 1: Sweeping Shadow Crescent Slash + Curving Homing Soul Wisp
                MagicCastVfx.SpawnCrescentSlashVfx(playerPos, dir, 1.45f, abyssViolet, monarchBlue, 1f);
                MagicSpellProjectile.Spawn(
                    wispSprite, spawnPos, dir, MagicFlightMode.HomingCurve,
                    Mathf.Max(1, Mathf.RoundToInt(dmg * 0.72f)), 16.5f, range + 2f, 0.95f,
                    abyssViolet, monarchBlue, false, currentTarget, owner, 1f, 0.5f, 0f, 0f, 0.75f, ParticleShapeKind.FlameWisp);
                break;

            case 1:
                // Hit 2: Reverse Crescent Slash + Twin Abyssal Pincer Fangs converging on target
                MagicCastVfx.SpawnCrescentSlashVfx(playerPos, dir, 1.60f, abyssViolet, Color.white, -1f);
                int fangDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.62f));
                MagicSpellProjectile.Spawn(
                    wispSprite, spawnPos, dir, MagicFlightMode.PincerConverge,
                    fangDmg, 16f, range + 2.5f, 0.92f, abyssViolet, monarchBlue,
                    false, currentTarget, owner, 1f, 0.6f, 0f, 0f, 0.65f, ParticleShapeKind.FlameWisp);
                MagicSpellProjectile.Spawn(
                    wispSprite, spawnPos, dir, MagicFlightMode.PincerConverge,
                    fangDmg, 16f, range + 2.5f, 0.92f, monarchBlue, abyssViolet,
                    false, currentTarget, owner, -1f, 0.6f, 0f, 0f, 0.65f, ParticleShapeKind.FlameWisp);
                break;

            case 2:
                // Hit 3: Shadow Spike Fissure — 3 sequential Shadow Pillars erupting along the ground
                int pillarDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.75f));
                float[] stepDists = { 2.0f, 3.8f, 5.6f };
                for (int i = 0; i < stepDists.Length; i++)
                {
                    Vector2 pPos = (Vector2)owner.position + dir * stepDists[i];
                    MagicCastVfx.SpawnShadowPillarEruption(
                        pPos, 1.55f, pillarDmg, necromancyShadowPillarSprite, shadowPoolSprite, i * 0.08f, 1.05f + i * 0.12f);
                }
                break;

            case 3:
                // Hit 4: Soul Siphon Sigil — Cursed Ground Nova that pulls enemies and grants Necromancy Energy
                Vector2 sigilCenter = GetSpellTargetPoint(spawnPos, dir, Mathf.Min(range, 5.4f));
                MagicCastVfx.SpawnGroundRuneDetonation(
                    sigilCenter, 2.55f, 0.14f, dmg,
                    abyssViolet, monarchBlue, necromancyAriseCircleSprite, true, 18f, ParticleShapeKind.FlameWisp);
                break;

            default:
                // Hit 5: Monarch's Abyssal Judgment — Huge Scythe Crescent + 4-Pillar Diamond + Abyssal Beam
                MagicCastVfx.SpawnCrescentSlashVfx(playerPos, dir, 2.05f, crimsonCore, abyssViolet, 1f);
                Vector2 center = GetSpellTargetPoint(spawnPos, dir, Mathf.Min(range, 5.2f));
                int diamondDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.55f));
                Vector2[] diamond =
                {
                    new Vector2(-1.35f, 0f),
                    new Vector2(1.35f, 0f),
                    new Vector2(0f, 1.15f),
                    new Vector2(0f, -1.15f)
                };
                for (int i = 0; i < diamond.Length; i++)
                {
                    MagicCastVfx.SpawnShadowPillarEruption(
                        center + diamond[i], 1.65f, diamondDmg, necromancyShadowPillarSprite, shadowPoolSprite, i * 0.05f, 1.25f);
                }
                MagicCastVfx.SpawnMagicBeam(
                    spawnPos, dir, range + 4.0f, 1.65f * widthScale, dmg,
                    abyssViolet, monarchBlue, 0.38f, ParticleShapeKind.FlameWisp);
                break;
        }
    }

    private void SpawnCustomProjectiles(GameObject prefab, Vector3 spawnPos, float baseAngle, float[] angles, int dmg, float range, float speed, float scale, Color tint, bool piercing)
    {
        for (int i = 0; i < angles.Length; i++)
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, baseAngle + angles[i]);
            GameObject bolt = Instantiate(prefab, spawnPos, rot);
            bolt.transform.localScale = Vector3.one * scale;

            var proj = bolt.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.UpdateProjectileRange(range);
                proj.UpdateMoveSpeed(speed);
                if (piercing) proj.SetPiercing(true);
                proj.SetCustomVfxColor(tint == Color.white ? customTrailFallbackColor : tint);
            }

            var ds = bolt.GetComponent<DamageSource>();
            if (ds != null) ds.SetDamage(dmg);

            var sr = bolt.GetComponent<SpriteRenderer>();
            if (sr != null && tint != Color.white) sr.color = tint;

            var tr = bolt.GetComponent<TrailRenderer>();
            if (tr != null)
            {
                Color trailCol = tint == Color.white ? customTrailFallbackColor : tint;
                tr.startColor = trailCol;
                tr.endColor = new Color(trailCol.r, trailCol.g, trailCol.b, 0f);
            }
        }
    }

    private void EmitCastParticles(int stepIdx, Vector3 origin, Vector2 forward)
    {
        if (comboParticleBurstCounts == null || stepIdx >= comboParticleBurstCounts.Length) return;
        int count = comboParticleBurstCounts[stepIdx];
        if (count <= 0) return;

        Vector2 fwd = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(fwd.y, fwd.x);
        bool isFinisher = stepIdx == 4;

        if (castBurstParticles != null)
        {
            for (int i = 0; i < count; i++)
            {
                var ep = new ParticleSystem.EmitParams();
                float ang = isFinisher ? (i / (float)count) * Mathf.PI * 2f : baseAngle + Random.Range(-0.95f, 0.95f);
                Vector2 vDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float spd = isFinisher ? Random.Range(2.4f, 5.6f) : Random.Range(1.6f, 4.4f);
                ep.position = origin + new Vector3(vDir.x * 0.28f, vDir.y * 0.28f, 0f);
                ep.velocity = new Vector3(vDir.x * spd, vDir.y * spd, 0f);
                ep.startSize = Random.Range(0.24f, isFinisher ? 0.62f : 0.44f);
                ep.startLifetime = Random.Range(0.32f, 0.72f);

                if (stepIdx <= 2) ep.startColor = (i % 2 == 0) ? castParticleColorA : castParticleColorB;
                else if (stepIdx == 3) ep.startColor = (i % 2 == 0) ? hit4Tint : castParticleColorA;
                else ep.startColor = (i % 2 == 0) ? castParticleFinisherColor : castParticleColorA;

                castBurstParticles.Emit(ep, 1);
            }
        }

        if (secondaryCastParticles != null)
        {
            int secCount = Mathf.Max(4, Mathf.RoundToInt(count * 0.75f));
            for (int i = 0; i < secCount; i++)
            {
                var ep = new ParticleSystem.EmitParams();
                float ang = isFinisher ? (i / (float)secCount) * Mathf.PI * 2f + 0.15f : baseAngle + Random.Range(-1.15f, 1.15f);
                Vector2 vDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float spd = isFinisher ? Random.Range(2.8f, 6.2f) : Random.Range(1.9f, 4.8f);
                ep.position = origin + new Vector3(vDir.x * 0.25f, vDir.y * 0.25f, 0f);
                ep.velocity = new Vector3(vDir.x * spd, vDir.y * spd, 0f);
                ep.startSize = Random.Range(0.18f, isFinisher ? 0.50f : 0.36f);
                ep.startLifetime = Random.Range(0.28f, 0.62f);
                ep.startColor = (i % 2 == 0) ? secondaryParticleColorA : secondaryParticleColorB;
                secondaryCastParticles.Emit(ep, 1);
            }
        }
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }

    private void AutoTargetClosestEnemy(bool forceImmediate)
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

        float radius = targetSearchRadius > 0f ? targetSearchRadius : (weaponInfo != null ? weaponInfo.weaponRange : 8f);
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

    private void FacePlayerDirection()
    {
        if (PlayerController.Instance == null || ActiveWeapon.Instance == null) return;
        RotateWeapon(GetPlayerToTargetOrAimDirection());
    }

    private void RotateWeapon(Vector2 dir)
    {
        if (ActiveWeapon.Instance == null || dir.sqrMagnitude <= 0.0001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        ActiveWeapon.Instance.transform.rotation = rot;
        if (enableMeleeCleave && weaponCollider != null) weaponCollider.transform.rotation = rot;
        if (mySpriteRenderer != null) mySpriteRenderer.flipY = Mathf.Abs(angle) > 90f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, targetSearchRadius);
    }

    public SkillInfo GetSkillQInfo()
    {
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            return new SkillInfo
            {
                skillName = "Skeleton Armor",
                cooldown = manaShieldCooldown,
                energyCost = 0f,
                energyGain = manaShieldToggleOnEnergyGain,
                icon = skillQIcon,
                accentColor = new Color(0.54f, 0.28f, 1f, 1f)
            };
        }

        bool isEpic = skillTheme == StaffSkillTheme.EpicCosmic;
        return new SkillInfo
        {
            skillName = isEpic ? "Shooting Stars" : "Mana Shield",
            cooldown = manaShieldCooldown,
            energyCost = 0f,
            energyGain = isEpic ? manaShieldToggleOnEnergyGain : (manaShieldOn ? 0f : manaShieldToggleOnEnergyGain),
            icon = skillQIcon,
            accentColor = isEpic ? new Color(0.68f, 0.52f, 1f, 1f) : new Color(0.45f, 0.92f, 1f, 1f)
        };
    }

    public SkillInfo GetSkillEInfo()
    {
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            return new SkillInfo
            {
                skillName = "Necromancy",
                cooldown = riftShiftCooldown,
                energyCost = 0f,
                energyGain = 0f,
                icon = skillEIcon,
                accentColor = new Color(0.60f, 0.22f, 1f, 1f)
            };
        }

        bool isEpic = skillTheme == StaffSkillTheme.EpicCosmic;
        return new SkillInfo
        {
            skillName = isEpic ? "Extinction" : "Rift Shift",
            cooldown = riftShiftCooldown,
            energyCost = riftShiftEnergyCost,
            energyGain = 0f,
            icon = skillEIcon,
            accentColor = isEpic ? new Color(0.92f, 0.25f, 0.58f, 1f) : new Color(0.55f, 0.88f, 1f, 1f)
        };
    }

    public bool CanUseSkillQ() => enableSkills;

    public bool CanUseSkillE()
    {
        if (!enableSkills) return false;
        if (skillTheme == StaffSkillTheme.LegendaryNecromancy || riftShiftEnergyCost <= 0f) return true;
        return PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy + 0.01f >= riftShiftEnergyCost;
    }

    public void UseSkillQ()
    {
        if (!CanUseSkillQ()) return;
        Vector2 dir = PlayerController.Instance != null ? PlayerController.Instance.GetAimDirection() : Vector2.right;

        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            PlayerController.Instance?.TriggerSkillQAnimation(dir);
            SetSkeletonArmor(true);
            if (PlayerController.Instance != null)
                StaffCombatVfx.PlayLegendarySkeletonArmorActivate(PlayerController.Instance.transform.position);
            return;
        }

        if (skillTheme == StaffSkillTheme.EpicCosmic)
        {
            PlayerController.Instance?.TriggerSkillQAnimation(dir);
            Vector2 center = GetSkillTargetCenter(3.8f);
            StartCoroutine(ShootingStarsRoutine(center));
            return;
        }

        SetManaShield(!manaShieldOn);
        PlayerController.Instance?.TriggerSkillQAnimation(dir);
        if (PlayerController.Instance != null)
        {
            EmitStaffSkillOrbs(PlayerController.Instance.transform.position + new Vector3(0f, 0.74f, 0f), 10);
        }
    }

    public void UseSkillE()
    {
        if (PlayerController.Instance == null) return;
        Vector2 dir = PlayerController.Instance.GetAimDirection();
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir.Normalize();

        if (skillTheme == StaffSkillTheme.LegendaryNecromancy)
        {
            PlayerController.Instance.TriggerSkillEAnimation(dir);
            Vector2 originPos = PlayerController.Instance.transform.position;
            StaffCombatVfx.PlayLegendaryAriseUltimate(originPos);
            var mgr = ShadowArmyManager.EnsureInstance();
            mgr.ConfigureAssets(soloLevelingShadowMaterial, necromancyShadowPillarSprite, shadowPoolSprite, shadowBoltSprite);
            mgr.CastNecromancyArise(originPos, 13f, 20f);
            StartCoroutine(NecromancyAriseCircleRoutine(originPos));
            if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.85f);
            return;
        }

        if (skillTheme == StaffSkillTheme.EpicCosmic)
        {
            PlayerController.Instance.TriggerSkillEAnimation(dir);
            Vector2 center = GetSkillTargetCenter(3.0f);
            StartCoroutine(ExtinctionRoutine(center));
            return;
        }

        Vector2 origin = PlayerController.Instance.transform.position;
        float safeDist = ComputeSafeTeleportDistance(origin, dir, riftShiftDistance);
        Vector2 dest = origin + dir * safeDist;

        SpawnRiftPortalVfx(origin, 0.28f);
        EmitStaffSkillOrbs(origin, 12);

        PlayerController.Instance.TeleportTo(dest);
        PlayerController.Instance.TriggerSkillEAnimation(dir);
        PlayerHealth.Instance?.GrantTemporaryInvulnerability(0.25f);

        StaffCombatVfx.PlayBasicRiftShift(origin, dest);
        SpawnRiftPortalVfx(dest, 0.34f);
        EmitStaffSkillOrbs(dest, 14);
    }

    private Vector2 GetSkillTargetCenter(float defaultDist)
    {
        AutoTargetClosestEnemy(true);
        if (autoAimEnabled && WeaponAutoAim.IsValidTarget(currentTarget))
        {
            return WeaponAutoAim.GetTargetAimPoint(currentTarget);
        }
        Vector2 origin = PlayerController.Instance != null ? (Vector2)PlayerController.Instance.transform.position : (Vector2)transform.position;
        Vector2 dir = PlayerController.Instance != null ? PlayerController.Instance.GetAimDirection() : Vector2.right;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        return origin + dir.normalized * defaultDist;
    }

    private IEnumerator ShootingStarsRoutine(Vector2 center)
    {
        StaffCombatVfx.PlayEpicShootingStarZone(center);
        GameObject zoneObj = null;
        SpriteRenderer zoneSr = null;
        if (shootingStarZoneSprite != null)
        {
            zoneObj = new GameObject("ShootingStarZoneVFX");
            zoneObj.transform.position = center;
            float s = shootingStarsRadius * 1.15f;
            zoneObj.transform.localScale = new Vector3(s, s, 1f);
            zoneSr = zoneObj.AddComponent<SpriteRenderer>();
            zoneSr.sprite = shootingStarZoneSprite;
            zoneSr.sortingOrder = 6;
            zoneSr.color = new Color(0.82f, 0.72f, 1f, 0.85f);
        }

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 25;
        int starDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * shootingStarDamageMult));

        float elapsed = 0f;
        float nextStar = 0f;
        while (elapsed < shootingStarsDuration)
        {
            elapsed += Time.deltaTime;
            if (zoneObj != null) zoneObj.transform.Rotate(0f, 0f, 36f * Time.deltaTime);

            if (elapsed >= nextStar)
            {
                nextStar += shootingStarsTickInterval;
                Vector2 randOffset = Random.insideUnitCircle * (shootingStarsRadius * 0.72f);
                StartCoroutine(SingleShootingStarRoutine(center + randOffset, starDmg, shootingStarsRadius * 0.65f));
            }
            yield return null;
        }

        if (zoneObj != null)
        {
            float fade = 0.25f;
            float t = 0f;
            while (t < fade && zoneObj != null)
            {
                t += Time.deltaTime;
                if (zoneSr != null) zoneSr.color = new Color(0.82f, 0.72f, 1f, 0.85f * (1f - t / fade));
                yield return null;
            }
            if (zoneObj != null) Destroy(zoneObj);
        }
    }

    private IEnumerator SingleShootingStarRoutine(Vector2 impactPos, int dmg, float aoeRadius)
    {
        Vector2 startPos = impactPos + new Vector2(-2.6f, 4.4f);
        GameObject starObj = null;
        if (shootingStarStreakSprite != null)
        {
            starObj = new GameObject("ShootingStarStreakVFX");
            starObj.transform.position = startPos;
            starObj.transform.localScale = Vector3.one * 1.15f;
            var sr = starObj.AddComponent<SpriteRenderer>();
            sr.sprite = shootingStarStreakSprite;
            sr.sortingOrder = 19;
        }

        float flight = 0.18f;
        float t = 0f;
        while (t < flight)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / flight);
            if (starObj != null) starObj.transform.position = Vector2.Lerp(startPos, impactPos, p * p);
            yield return null;
        }
        if (starObj != null) Destroy(starObj);

        DealCircleAoeDamage(impactPos, aoeRadius, dmg);
        StaffCombatVfx.PlayEpicShootingStarImpact(impactPos);
        EmitCosmicExplosion(impactPos, 14, false);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.16f);
    }

    private IEnumerator ExtinctionRoutine(Vector2 center)
    {
        StaffCombatVfx.PlayEpicExtinctionWarning(center);
        // Load crater & sky-eclipse fallback sprites safely if not serialized on older prefab instances
        Sprite craterSprite = extinctionCraterSprite != null ? extinctionCraterSprite : Resources.Load<Sprite>("VFX/EpicStaff_Extinction_Crater");
        Sprite warningSprite = Resources.Load<Sprite>("VFX/EpicStaff_Extinction_WarningSeal");
        if (warningSprite == null) warningSprite = extinctionShockwaveSprite;

        // 1. Sky-Darkening Eclipse Veil over camera during meteor descent
        if (extinctionEclipseObj != null) Destroy(extinctionEclipseObj);
        extinctionEclipseObj = CreateCameraOverlay("ExtinctionSkyEclipse", new Color(0.05f, 0.01f, 0.10f, 0f), 17);
        GameObject eclipseObj = extinctionEclipseObj;
        SpriteRenderer eclipseSr = eclipseObj != null ? eclipseObj.GetComponent<SpriteRenderer>() : null;

        // 2. Ground Target Seal + Contracting Shadow
        GameObject sigilObj = null;
        SpriteRenderer sigilSr = null;
        if (warningSprite != null)
        {
            sigilObj = new GameObject("ExtinctionTargetSigil");
            sigilObj.transform.position = center;
            float sigScale = extinctionRadius * 0.56f;
            sigilObj.transform.localScale = new Vector3(sigScale, sigScale, 1f);
            sigilSr = sigilObj.AddComponent<SpriteRenderer>();
            sigilSr.sprite = warningSprite;
            sigilSr.sortingOrder = 6;
            sigilSr.color = new Color(1f, 0.22f, 0.35f, 0.78f);
        }

        GameObject shadowObj = null;
        SpriteRenderer shadowSr = null;
        Sprite poolSp = Resources.Load<Sprite>("VFX/ShadowPool");
        if (poolSp != null)
        {
            shadowObj = new GameObject("ExtinctionMeteorShadow");
            shadowObj.transform.position = center;
            shadowObj.transform.localScale = new Vector3(0.35f, 0.22f, 1f);
            shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = poolSp;
            shadowSr.sortingOrder = 7;
            shadowSr.color = new Color(0.02f, 0.01f, 0.04f, 0.2f);
        }

        // 3. Giant Madara Tengai-Shinsei Asteroid plummeting diagonally with blazing embers
        Vector2 startPos = center + new Vector2(2.6f, 8.2f);
        GameObject meteorObj = null;
        if (extinctionAsteroidSprite != null)
        {
            meteorObj = new GameObject("ExtinctionAsteroid");
            meteorObj.transform.position = startPos;
            meteorObj.transform.localScale = Vector3.one * 0.95f;
            var mSr = meteorObj.AddComponent<SpriteRenderer>();
            mSr.sprite = extinctionAsteroidSprite;
            mSr.sortingOrder = 22;
        }

        float dropTime = 0.72f;
        float elapsed = 0f;
        float trailTimer = 0f;
        while (elapsed < dropTime)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / dropTime);
            // Accelerating cubic slam for heavy meteorite impact feel
            float ease = p * p * (0.35f + 0.65f * p);
            if (meteorObj != null)
            {
                meteorObj.transform.position = Vector2.Lerp(startPos, center, Mathf.Clamp01(ease));
                float growScale = Mathf.Lerp(0.95f, 2.05f, p);
                meteorObj.transform.localScale = Vector3.one * growScale;
                meteorObj.transform.Rotate(0f, 0f, -46f * Time.deltaTime);
            }
            if (eclipseSr != null)
            {
                eclipseSr.color = new Color(0.05f, 0.01f, 0.10f, Mathf.Lerp(0f, 0.46f, Mathf.Sin(p * Mathf.PI * 0.5f)));
            }
            if (sigilSr != null)
            {
                float pulse = 0.62f + 0.35f * Mathf.Sin(elapsed * 22f);
                sigilSr.color = new Color(1f, 0.28f, 0.22f, pulse);
                sigilObj.transform.Rotate(0f, 0f, 45f * Time.deltaTime);
            }
            if (shadowSr != null)
            {
                float sScale = Mathf.Lerp(0.4f, extinctionRadius * 0.78f, p);
                shadowObj.transform.localScale = new Vector3(sScale, sScale * 0.58f, 1f);
                shadowSr.color = new Color(0.02f, 0.01f, 0.04f, Mathf.Lerp(0.18f, 0.85f, p));
            }
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f && meteorObj != null)
            {
                trailTimer = 0.028f;
                EmitExtinctionTrail(meteorObj.transform.position);
            }
            yield return null;
        }

        if (meteorObj != null) Destroy(meteorObj);
        if (sigilObj != null) Destroy(sigilObj);
        if (shadowObj != null) Destroy(shadowObj);

        // 4. CATACLYSMIC EXTINCTION IMPACT!
        StaffCombatVfx.PlayEpicExtinctionImpact(center);
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 25;
        int massiveDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * extinctionDamageMult));
        DealCircleAoeDamage(center, extinctionRadius, massiveDmg);

        if (ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(2.65f);
        }

        // Flash eclipse overlay bright molten crimson-white briefly then fade out cleanly
        if (eclipseSr != null)
        {
            StartCoroutine(FlashAndClearOverlayRoutine(eclipseObj, eclipseSr));
        }

        // Stamp shattered glowing Crater onto the dungeon floor
        if (craterSprite != null)
        {
            StartCoroutine(ExtinctionCraterRoutine(center, craterSprite));
        }

        // Scorching 2-stage expanding Shockwave Blast Rings + 90+ fiery particles & aftershocks!
        EmitExtinctionExplosionBurst(center, 58, true);
        if (extinctionShockwaveSprite != null)
        {
            StartCoroutine(ExpandingBlastRingRoutine(center, extinctionShockwaveSprite, extinctionRadius * 0.28f, extinctionRadius * 0.78f, 0.42f, new Color(1f, 0.78f, 0.42f, 1f), 20));
            StartCoroutine(DelayedAftershockRoutine(center, extinctionShockwaveSprite));
        }
    }

    private static GameObject CreateCameraOverlay(string name, Color initialColor, int sortingOrder)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        var go = new GameObject(name);
        go.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        go.transform.localScale = new Vector3(42f, 26f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        sr.sortingOrder = sortingOrder;
        sr.color = initialColor;
        return go;
    }

    private IEnumerator FlashAndClearOverlayRoutine(GameObject overlay, SpriteRenderer sr)
    {
        Camera cam = Camera.main;
        // Brief blinding molten impact flash
        float t = 0f;
        while (t < 0.08f && overlay != null)
        {
            t += Time.deltaTime;
            if (cam != null) overlay.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            sr.color = Color.Lerp(new Color(1f, 0.68f, 0.42f, 0.55f), new Color(0.18f, 0.04f, 0.22f, 0.42f), t / 0.08f);
            yield return null;
        }
        t = 0f;
        while (t < 0.45f && overlay != null)
        {
            t += Time.deltaTime;
            if (cam != null) overlay.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            float p = Mathf.Clamp01(t / 0.45f);
            sr.color = new Color(0.12f, 0.03f, 0.16f, 0.42f * (1f - p));
            yield return null;
        }
        if (overlay != null) Destroy(overlay);
    }

    private IEnumerator ExtinctionCraterRoutine(Vector2 center, Sprite craterSprite)
    {
        var go = new GameObject("ExtinctionCraterVFX");
        go.transform.position = center;
        float s = extinctionRadius * 0.52f;
        go.transform.localScale = new Vector3(s, s * 0.78f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = craterSprite;
        sr.sortingOrder = 5;
        sr.color = new Color(1f, 0.92f, 0.85f, 0.95f);

        yield return new WaitForSeconds(1.55f);
        float t = 0f;
        float fade = 0.85f;
        while (t < fade && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / fade);
            sr.color = new Color(0.85f, 0.65f, 0.9f, 0.95f * (1f - p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private IEnumerator ExpandingBlastRingRoutine(Vector2 center, Sprite sprite, float startMult, float endMult, float dur, Color tint, int order)
    {
        var waveObj = new GameObject("ExtinctionShockwaveVFX");
        waveObj.transform.position = center;
        Vector3 initScale = Vector3.one * startMult;
        Vector3 targetScale = Vector3.one * endMult;
        waveObj.transform.localScale = initScale;
        var wSr = waveObj.AddComponent<SpriteRenderer>();
        wSr.sprite = sprite;
        wSr.sortingOrder = order;

        float t = 0f;
        while (t < dur && waveObj != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            waveObj.transform.localScale = Vector3.Lerp(initScale, targetScale, 1f - (1f - p) * (1f - p));
            waveObj.transform.Rotate(0f, 0f, 32f * Time.deltaTime);
            wSr.color = new Color(tint.r, tint.g, tint.b, 1f - p * p);
            yield return null;
        }
        if (waveObj != null) Destroy(waveObj);
    }

    private IEnumerator DelayedAftershockRoutine(Vector2 center, Sprite shockwaveSprite)
    {
        yield return new WaitForSeconds(0.09f);
        StartCoroutine(ExpandingBlastRingRoutine(center, shockwaveSprite, extinctionRadius * 0.35f, extinctionRadius * 0.96f, 0.48f, new Color(0.82f, 0.32f, 1f, 0.95f), 19));
        EmitExtinctionExplosionBurst(center, 38, false);
        yield return new WaitForSeconds(0.16f);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.95f);
        EmitCosmicExplosion(center + new Vector2(-1.1f, 0.6f), 16, true);
        EmitCosmicExplosion(center + new Vector2(1.2f, -0.5f), 16, true);
    }

    private void EmitExtinctionTrail(Vector3 origin)
    {
        if (staffSkillParticles == null)
        {
            staffSkillParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StaffSkillParticles",
                null,
                ParticleShapeKind.FlameWisp,
                21
            );
        }
        for (int i = 0; i < 6; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            Vector2 jitter = Random.insideUnitCircle * 0.55f;
            ep.position = origin + new Vector3(jitter.x, jitter.y, 0f);
            ep.velocity = new Vector3(Random.Range(0.4f, 1.8f), Random.Range(2.2f, 5.2f), 0f);
            ep.startSize = Random.Range(0.38f, 0.78f);
            ep.startLifetime = Random.Range(0.28f, 0.52f);
            ep.startColor = (i % 3 == 0)
                ? new Color(1f, 0.48f, 0.14f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.98f, 0.22f, 0.46f, 0.96f) : new Color(0.55f, 0.18f, 0.96f, 0.95f));
            staffSkillParticles.Emit(ep, 1);
        }
    }

    private void EmitExtinctionExplosionBurst(Vector3 origin, int count, bool fieryPrimary)
    {
        if (staffSkillParticles == null)
        {
            staffSkillParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StaffSkillParticles",
                null,
                ParticleShapeKind.FlameWisp,
                21
            );
        }
        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = Random.Range(3.2f, 9.8f);
            ep.position = origin + new Vector3(dir.x * 0.4f, dir.y * 0.3f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.5f, 2.2f), 0f);
            ep.startSize = Random.Range(0.40f, 0.88f);
            ep.startLifetime = Random.Range(0.40f, 0.80f);
            if (fieryPrimary)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(1f, 0.82f, 0.30f, 0.98f)
                    : ((i % 3 == 1) ? new Color(1f, 0.30f, 0.16f, 0.96f) : new Color(0.75f, 0.18f, 0.92f, 0.96f));
            }
            else
            {
                ep.startColor = (i % 2 == 0) ? new Color(0.68f, 0.22f, 1f, 0.96f) : new Color(0.98f, 0.24f, 0.54f, 0.96f);
            }
            staffSkillParticles.Emit(ep, 1);
        }
    }

    private void DealCircleAoeDamage(Vector2 center, float radius, int damage)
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
                enemy.TakeDamage(damage);
                continue;
            }

            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(damage);
            }
        }
    }

    private void EmitCosmicExplosion(Vector3 origin, int count, bool isExtinction)
    {
        if (staffSkillParticles == null)
        {
            staffSkillParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StaffSkillParticles",
                null,
                isExtinction ? ParticleShapeKind.FlameWisp : ParticleShapeKind.SharpSpark,
                20
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = isExtinction ? Random.Range(2.8f, 7.6f) : Random.Range(1.6f, 4.2f);
            ep.position = origin + new Vector3(dir.x * 0.3f, dir.y * 0.25f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.2f, 1.4f), 0f);
            ep.startSize = isExtinction ? Random.Range(0.32f, 0.65f) : Random.Range(0.20f, 0.38f);
            ep.startLifetime = isExtinction ? Random.Range(0.35f, 0.65f) : Random.Range(0.22f, 0.42f);
            if (isExtinction)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.98f, 0.26f, 0.54f, 0.96f)
                    : ((i % 3 == 1) ? new Color(0.68f, 0.20f, 0.94f, 0.96f) : new Color(0.14f, 0.06f, 0.22f, 0.96f));
            }
            else
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(1f, 0.94f, 0.65f, 0.96f)
                    : ((i % 3 == 1) ? new Color(0.55f, 0.88f, 1f, 0.95f) : new Color(0.72f, 0.46f, 1f, 0.95f));
            }
            staffSkillParticles.Emit(ep, 1);
        }
    }

    private float ComputeSafeTeleportDistance(Vector2 origin, Vector2 dir, float maxDist)
    {
        int layerMask = PlayerController.Instance != null
            ? Physics2D.GetLayerCollisionMask(PlayerController.Instance.gameObject.layer)
            : Physics2D.DefaultRaycastLayers;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.24f, dir, maxDist, layerMask);
        float best = maxDist;
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (PlayerController.Instance != null && col.transform.IsChildOf(PlayerController.Instance.transform)) continue;
            if (hits[i].distance <= 0.05f) continue; // Ignore overlapping non-blocking boundary/confiner colliders
            if (col.GetComponent<EnemyHealth>() != null || col.GetComponent<DummyTarget>() != null) continue;
            best = Mathf.Min(best, Mathf.Max(0.25f, hits[i].distance - 0.15f));
        }
        return best;
    }

    private void SetManaShield(bool active)
    {
        manaShieldOn = active;
        PlayerHealth.Instance?.SetManaShieldActive(active, manaShieldEnergyPerDamage);
        if (active)
        {
            if (manaShieldBubbleObj == null && manaShieldBubbleSprite != null && PlayerController.Instance != null)
            {
                manaShieldBubbleObj = new GameObject("ManaShieldBubbleVFX");
                manaShieldBubbleObj.transform.SetParent(PlayerController.Instance.transform, false);
                manaShieldBubbleObj.transform.localPosition = new Vector3(0f, 0.74f, 0f);
                manaShieldBubbleObj.transform.localScale = Vector3.one * 1.12f;
                var sr = manaShieldBubbleObj.AddComponent<SpriteRenderer>();
                sr.sprite = manaShieldBubbleSprite;
                sr.sortingOrder = 14;
                sr.color = new Color(0.65f, 0.96f, 1f, 0.62f);
            }
        }
        else if (manaShieldBubbleObj != null)
        {
            Destroy(manaShieldBubbleObj);
            manaShieldBubbleObj = null;
        }
    }

    private void UpdateManaShieldVisual()
    {
        if (!manaShieldOn || manaShieldBubbleObj == null) return;
        float s = 1.12f + 0.045f * Mathf.Sin(Time.time * 4.5f);
        manaShieldBubbleObj.transform.localScale = Vector3.one * s;
        manaShieldBubbleObj.transform.localPosition = new Vector3(0f, 0.74f, 0f);
        var sr = manaShieldBubbleObj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            bool hasEnergy = PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy > 0.01f;
            float baseA = hasEnergy ? 0.62f : 0.22f;
            sr.color = new Color(0.65f, 0.96f, 1f, baseA + 0.08f * Mathf.Sin(Time.time * 6f));
        }
    }

    private void SpawnRiftPortalVfx(Vector2 pos, float duration)
    {
        if (riftPortalSprite == null) return;
        var go = new GameObject("RiftPortalVFX");
        go.transform.position = pos + new Vector2(0f, 0.12f);
        go.transform.localScale = Vector3.one * 0.95f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = riftPortalSprite;
        sr.sortingOrder = 16;
        sr.color = new Color(0.75f, 0.96f, 1f, 0.92f);
        StartCoroutine(ShrinkFadePortalRoutine(go, sr, duration));
    }

    private IEnumerator ShrinkFadePortalRoutine(GameObject go, SpriteRenderer sr, float duration)
    {
        float t = 0f;
        Vector3 startScale = go.transform.localScale;
        while (t < duration && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            go.transform.localScale = Vector3.Lerp(startScale * 1.15f, startScale * 0.35f, p);
            sr.color = new Color(0.75f, 0.96f, 1f, 0.92f * (1f - p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void EmitStaffSkillOrbs(Vector3 origin, int count)
    {
        if (staffSkillParticles == null)
        {
            staffSkillParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StaffSkillParticles",
                null,
                ParticleShapeKind.SoftGlowOrb,
                18
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = Random.Range(1.2f, 3.0f);
            ep.position = origin + new Vector3(dir.x * 0.2f, dir.y * 0.2f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + 0.3f, 0f);
            ep.startSize = Random.Range(0.16f, 0.30f);
            ep.startLifetime = Random.Range(0.24f, 0.44f);
            ep.startColor = (i % 2 == 0) ? new Color(0.55f, 0.94f, 1f, 0.92f) : new Color(0.85f, 0.98f, 1f, 0.90f);
            staffSkillParticles.Emit(ep, 1);
        }
    }

    private void SetSkeletonArmor(bool active)
    {
        if (PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.SetSkeletonArmorActive(active);
            PlayerHealth.Instance.OnSkeletonArmorBlockedHit -= HandleSkeletonArmorBlockedHit;
            if (active)
            {
                PlayerHealth.Instance.OnSkeletonArmorBlockedHit += HandleSkeletonArmorBlockedHit;
            }
        }

        if (active)
        {
            skeletonArmorRemaining = Mathf.Max(0.5f, skeletonArmorDuration);
            if (skeletonArmorCageObj == null && skeletonArmorCageSprite != null && PlayerController.Instance != null)
            {
                skeletonArmorCageObj = new GameObject("SkeletonArmorCageVFX");
                skeletonArmorCageObj.transform.SetParent(PlayerController.Instance.transform, false);
                skeletonArmorCageObj.transform.localPosition = new Vector3(0f, 0.74f, 0f);
                skeletonArmorCageObj.transform.localScale = Vector3.one * 1.06f;
                var sr = skeletonArmorCageObj.AddComponent<SpriteRenderer>();
                sr.sprite = skeletonArmorCageSprite;
                sr.sortingOrder = 15;
                sr.color = new Color(0.96f, 0.92f, 0.98f, 0.96f);
            }
            if (PlayerController.Instance != null)
            {
                EmitNecroticParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.65f, 0f), 20, true);
            }
        }
        else
        {
            skeletonArmorRemaining = 0f;
            if (skeletonArmorCageObj != null)
            {
                Destroy(skeletonArmorCageObj);
                skeletonArmorCageObj = null;
            }
        }
    }

    private void UpdateSkeletonArmor()
    {
        if (skeletonArmorRemaining <= 0f) return;
        skeletonArmorRemaining -= Time.deltaTime;
        if (skeletonArmorRemaining <= 0f)
        {
            SetSkeletonArmor(false);
            return;
        }

        if (skeletonArmorCageObj != null)
        {
            float breath = Mathf.Sin(Time.time * 4.2f);
            float pulseX = 1.06f + 0.035f * breath;
            float pulseY = 1.06f + 0.025f * breath;
            skeletonArmorCageObj.transform.localScale = new Vector3(pulseX, pulseY, 1f);
            skeletonArmorCageObj.transform.localPosition = new Vector3(0f, 0.74f + 0.025f * breath, 0f);
            skeletonArmorCageObj.transform.localRotation = Quaternion.identity;
        }

        skeletonArmorVfxPulseTimer -= Time.deltaTime;
        if (skeletonArmorVfxPulseTimer <= 0f && PlayerController.Instance != null)
        {
            skeletonArmorVfxPulseTimer = 0.14f;
            EmitNecroticParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.65f, 0f), 3, true);
        }
    }

    private void HandleSkeletonArmorBlockedHit()
    {
        if (PlayerController.Instance == null) return;
        EmitNecroticParticles(PlayerController.Instance.transform.position + new Vector3(0f, 0.65f, 0f), 14, true);
        if (skeletonArmorCageObj != null)
        {
            skeletonArmorCageObj.transform.localScale = Vector3.one * 1.24f;
        }
    }

    private IEnumerator NecromancyAriseCircleRoutine(Vector2 origin)
    {
        EmitNecroticParticles(origin + new Vector2(0f, 0.15f), 28, false);
        ShadowArmyManager.Instance?.SpawnArisePillarAt(origin + new Vector2(-1.6f, 0.3f));
        ShadowArmyManager.Instance?.SpawnArisePillarAt(origin + new Vector2(1.6f, 0.3f));
        if (necromancyAriseCircleSprite == null) yield break;

        var circleObj = new GameObject("NecromancyAriseCircleVFX");
        circleObj.transform.position = origin;
        circleObj.transform.localScale = Vector3.one * 0.25f;
        var sr = circleObj.AddComponent<SpriteRenderer>();
        sr.sprite = necromancyAriseCircleSprite;
        sr.sortingOrder = 6;
        sr.color = new Color(0.68f, 0.30f, 1f, 0.95f);

        float expandDur = 0.35f;
        float holdDur = 1.65f;
        float total = expandDur + holdDur;
        float t = 0f;
        while (t < total && circleObj != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / expandDur);
            float scale = Mathf.Lerp(0.25f, 1.55f, 1f - (1f - p) * (1f - p));
            circleObj.transform.localScale = new Vector3(scale, scale * 0.85f, 1f);
            circleObj.transform.Rotate(0f, 0f, -24f * Time.deltaTime);

            float fadeP = t > expandDur ? Mathf.Clamp01((t - expandDur) / holdDur) : 0f;
            sr.color = new Color(0.68f, 0.30f, 1f, 0.95f * (1f - fadeP * fadeP));
            yield return null;
        }
        if (circleObj != null) Destroy(circleObj);
    }

    private void EmitNecroticParticles(Vector3 origin, int count, bool isSkeletonArmor)
    {
        if (staffSkillParticles == null)
        {
            staffSkillParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "StaffSkillParticles",
                null,
                ParticleShapeKind.FlameWisp,
                19
            );
        }

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = isSkeletonArmor ? Random.Range(0.9f, 2.4f) : Random.Range(1.8f, 5.2f);
            ep.position = origin + new Vector3(dir.x * 0.35f, dir.y * 0.28f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.4f, 1.4f), 0f);
            ep.startSize = isSkeletonArmor ? Random.Range(0.18f, 0.34f) : Random.Range(0.28f, 0.56f);
            ep.startLifetime = isSkeletonArmor ? Random.Range(0.26f, 0.48f) : Random.Range(0.36f, 0.72f);
            if (isSkeletonArmor)
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.98f, 0.18f, 0.34f, 0.96f)
                    : ((i % 3 == 1) ? new Color(0.62f, 0.14f, 0.92f, 0.94f) : new Color(0.16f, 0.05f, 0.12f, 0.95f));
            }
            else
            {
                ep.startColor = (i % 3 == 0)
                    ? new Color(0.06f, 0.02f, 0.14f, 0.96f)
                    : ((i % 3 == 1) ? new Color(0.56f, 0.18f, 1f, 0.95f) : new Color(0.18f, 0.62f, 1f, 0.95f));
            }
            staffSkillParticles.Emit(ep, 1);
        }
    }
}
