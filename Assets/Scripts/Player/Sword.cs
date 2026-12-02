using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SwordSkillTheme
{
    BasicWhirlwind = 0,
    EpicDarkFlame = 1,
    LegendaryHoly = 2
}

public class Sword : MonoBehaviour, IWeapon, ISkillWeapon
{
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private RuntimeAnimatorController playerAnimatorOverride;
    [SerializeField] private float weaponColliderScale = 1f;

    [Header("Custom Particle VFX (Optional)")]
    [SerializeField] private ParticleSystem holyBurstParticles;
    [SerializeField] private int[] comboParticleBurstCounts = { 14, 18, 24, 32, 55 };

    [Header("Weapon Skills (Q & E)")]
    [SerializeField] private bool enableSkills = false;
    [SerializeField] private SwordSkillTheme skillTheme = SwordSkillTheme.BasicWhirlwind;
    [SerializeField] private float normalAttackEnergyGain = 8f;
    [SerializeField] private Sprite skillQIcon;
    [SerializeField] private Sprite ultFormSkillQIcon;
    [SerializeField] private Sprite skillEIcon;
    [SerializeField] private Sprite heavySlashVfxSprite;
    [SerializeField] private Sprite whirlwindVfxSprite;
    [SerializeField] private float heavySlashCooldown = 5f;
    [SerializeField] private float heavySlashEnergyGain = 25f;
    [SerializeField] private float heavySlashDamageMult = 2.8f;
    [SerializeField] private float heavySlashColliderScale = 1.65f;
    [SerializeField] private float whirlwindCooldown = 10f;
    [SerializeField] private float whirlwindEnergyCost = 100f;
    [SerializeField] private float whirlwindDuration = 3.0f;
    [SerializeField] private float whirlwindTickInterval = 0.25f;
    [SerializeField] private float whirlwindDpsMultiplier = 2.0f;
    [SerializeField] private float whirlwindRadius = 2.4f;

    [Header("Epic Sword: Dark Slash (Q) & Black Flame (E)")]
    [SerializeField] private RuntimeAnimatorController blackFlameAnimatorOverride;
    [SerializeField] private Sprite blackFlameSlashVfxSprite;
    [SerializeField] private float darknessPoisonDuration = 3.0f;
    [SerializeField] private int darknessPoisonTickDamage = 12;
    [SerializeField] private float darknessDefenseReduction = 0.10f;
    [SerializeField] private float blackFlameDuration = 10.0f;
    [SerializeField] private float blackFlameBurnDuration = 3.0f;
    [SerializeField] private int blackFlameBurnTickDamage = 15;
    [SerializeField] private float blackFlameDefenseReduction = 0.10f;
    [SerializeField] private float[] blackFlameComboDamageMults = { 1.35f, 1.65f, 2.05f, 2.55f, 3.50f };

    [Header("Legendary Sword: Holy Light (Q) & Holy Armor (E)")]
    [SerializeField] private RuntimeAnimatorController holyArmorAnimatorOverride;
    [SerializeField] private Sprite holyArmorSlashVfxSprite;
    [SerializeField] private float holyLightHealPercent = 0.50f;
    [SerializeField] private float holyArmorDuration = 20.0f;
    [SerializeField] private float holyArmorBonusMaxHpPercent = 0.50f;
    [SerializeField] private float holyBurnDuration = 3.0f;
    [SerializeField] private float holyBurnMaxHpPercent = 0.05f;
    [SerializeField] private float holyIgnoreDefensePercent = 0.02f;
    [SerializeField] private float[] holyArmorComboDamageMults = { 1.45f, 1.80f, 2.25f, 2.85f, 3.85f };

    [Header("Skill VFX Intensity (Basic vs Higher Tiers)")]
    [SerializeField] private float heavySlashVfxScale = 1.15f;
    [SerializeField] private Color heavySlashVfxColor = new Color(0.92f, 0.94f, 0.98f, 0.70f);
    [SerializeField] private int heavySlashParticleCount = 6;
    [SerializeField] private float heavySlashShake = 0.35f;
    [SerializeField] private float whirlwindVfxScale = 2.0f;
    [SerializeField] private Color whirlwindVfxColor = new Color(1f, 1f, 1f, 0.95f);
    [SerializeField] private int whirlwindTickParticleCount = 0;
    [SerializeField] private float whirlwindTickShake = 0.05f;
    [SerializeField] private Color skillParticleColorA = new Color(0.92f, 0.94f, 0.98f, 0.65f);
    [SerializeField] private Color skillParticleColorB = new Color(0.75f, 0.78f, 0.84f, 0.55f);

    [Header("5-Hit Combo Settings")]
    [SerializeField] private float comboResetWindow = 1.15f;
    [SerializeField] private float[] comboDamageMultipliers = { 1.0f, 1.2f, 1.45f, 1.75f, 2.5f };
    [SerializeField] private float[] comboCooldowns = { 0.28f, 0.30f, 0.34f, 0.40f, 0.58f };
    [SerializeField] private float[] comboActiveDelays = { 0.07f, 0.08f, 0.09f, 0.11f, 0.16f };
    [SerializeField] private float[] comboActiveDurations = { 0.16f, 0.16f, 0.18f, 0.22f, 0.24f };
    [SerializeField] private float[] comboLungeSpeeds = { 1.8f, 2.5f, 6.0f, 3.2f, 4.8f };
    [SerializeField] private float[] comboLungeDurations = { 0.10f, 0.10f, 0.13f, 0.12f, 0.14f };
    [SerializeField] private float[] comboShakeForces = { 0f, 0f, 0.25f, 0.55f, 1.2f };

    private Transform weaponCollider;
    private DamageSource damageSource;
    private Animator myAnimator;

    private GameObject slashAnim;
    private Coroutine colliderRoutine;
    private Coroutine whirlwindRoutine;
    private float blackFlameRemaining = 0f;
    private float blackFlameAuraTimer = 0f;
    private float holyArmorRemaining = 0f;
    private float holyArmorAuraTimer = 0f;
    private GameObject activeWhirlwindVfx;
    private ParticleSystem skillParticleSystem;
    private Vector2 activeAttackDir = Vector2.right;
    private int currentComboIndex = 0;
    private int lastAttackStepIndex = 0;
    private float lastAttackTime = -999f;

    public int CurrentComboStep => lastAttackStepIndex + 1;
    public float NormalAttackEnergyGain => normalAttackEnergyGain;
    public float UltimateActiveRemaining => Mathf.Max(blackFlameRemaining, holyArmorRemaining);
    public float UltimateActiveDuration => skillTheme == SwordSkillTheme.LegendaryHoly ? holyArmorDuration : blackFlameDuration;
    public string UltimateActiveLabel => skillTheme == SwordSkillTheme.LegendaryHoly ? "ARM" : "FLM";

    private void Awake()
    {
        myAnimator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        InitializeWeaponSetup();
    }

    private void Start()
    {
        InitializeWeaponSetup();
        var slashPointObj = GameObject.Find("SlashSpawnPoint");
        if (slashPointObj != null) slashAnimSpawnPoint = slashPointObj.transform;
    }

    private void InitializeWeaponSetup()
    {
        if (PlayerController.Instance == null) return;
        weaponCollider = PlayerController.Instance.GetWeaponCollider();
        if (weaponCollider != null)
        {
            damageSource = weaponCollider.GetComponent<DamageSource>();
            weaponCollider.localScale = Vector3.one * weaponColliderScale;
        }
        RuntimeAnimatorController activeCtrl = (holyArmorRemaining > 0f && holyArmorAnimatorOverride != null)
            ? holyArmorAnimatorOverride
            : ((blackFlameRemaining > 0f && blackFlameAnimatorOverride != null) ? blackFlameAnimatorOverride : playerAnimatorOverride);
        PlayerController.Instance.SetWeaponAnimatorOverride(activeCtrl);
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 20;
        damageSource?.SetDamage(baseDmg);
    }

    private void OnDisable()
    {
        if (colliderRoutine != null)
        {
            StopCoroutine(colliderRoutine);
            colliderRoutine = null;
        }
        if (whirlwindRoutine != null)
        {
            StopCoroutine(whirlwindRoutine);
            whirlwindRoutine = null;
            PlayerController.Instance?.SetWhirlwindAnimation(false);
        }
        blackFlameRemaining = 0f;
        if (holyArmorRemaining > 0f)
        {
            holyArmorRemaining = 0f;
            PlayerHealth.Instance?.SetBonusMaxHealth(0);
        }
        damageSource?.ClearHitCallback();
        if (activeWhirlwindVfx != null)
        {
            Destroy(activeWhirlwindVfx);
            activeWhirlwindVfx = null;
        }
        if (weaponCollider != null)
        {
            weaponCollider.gameObject.SetActive(false);
        }

        bool anotherSwordActive = ActiveWeapon.Instance != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != (MonoBehaviour)this
            && ActiveWeapon.Instance.CurrentActiveWeapon is Sword;

        bool anotherOverrider = ActiveWeapon.Instance != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != (MonoBehaviour)this
            && (ActiveWeapon.Instance.CurrentActiveWeapon is Sword
                || ActiveWeapon.Instance.CurrentActiveWeapon is Bow
                || ActiveWeapon.Instance.CurrentActiveWeapon is Staff);

        if (!anotherSwordActive)
        {
            if (weaponCollider != null) weaponCollider.localScale = Vector3.one;
            damageSource?.ResetDamageToWeaponDefault();
        }
        if (!anotherOverrider)
        {
            PlayerController.Instance?.SetWeaponAnimatorOverride(null);
        }
    }

    private void Update()
    {
        FacePlayerDirection();

        if (blackFlameRemaining > 0f)
        {
            blackFlameRemaining = Mathf.Max(0f, blackFlameRemaining - Time.deltaTime);
            blackFlameAuraTimer -= Time.deltaTime;
            if (blackFlameAuraTimer <= 0f)
            {
                blackFlameAuraTimer = 0.09f;
                Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
                EmitBlackFlameParticles(p + new Vector3(0f, 0.1f, 0f), 3, false);
            }
            if (blackFlameRemaining <= 0f)
            {
                PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
            }
        }

        if (holyArmorRemaining > 0f)
        {
            holyArmorRemaining = Mathf.Max(0f, holyArmorRemaining - Time.deltaTime);
            holyArmorAuraTimer -= Time.deltaTime;
            if (holyArmorAuraTimer <= 0f)
            {
                holyArmorAuraTimer = 0.11f;
                Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
                EmitHolyArmorParticles(p + new Vector3(0f, 0.15f, 0f), 3, false);
            }
            if (holyArmorRemaining <= 0f)
            {
                PlayerHealth.Instance?.SetBonusMaxHealth(0);
                PlayerController.Instance?.SetWeaponAnimatorOverride(playerAnimatorOverride);
            }
        }
    }

    public WeaponInfo GetWeaponInfo()
    {
        return weaponInfo;
    }

    public int GetComboLength()
    {
        if (skillTheme == SwordSkillTheme.BasicWhirlwind) return 3;
        if (skillTheme == SwordSkillTheme.LegendaryHoly) return 4;
        return 5; // EpicDarkFlame: blistering 5-hit dual-cutlass flurry
    }

    private int GetAnimStepForCombo(int stepIdx)
    {
        if (skillTheme == SwordSkillTheme.LegendaryHoly)
        {
            // 4-Hit Sovereign Greatsword: Sweep(1) -> Cross(2) -> Heavy Cleave(4) -> Excalibur Finisher(5)
            int[] map = { 1, 2, 4, 5 };
            return map[Mathf.Clamp(stepIdx, 0, map.Length - 1)];
        }
        return stepIdx + 1;
    }

    private float GetStyleCooldown(int stepIdx)
    {
        if (skillTheme == SwordSkillTheme.BasicWhirlwind)
        {
            float[] cd = { 0.26f, 0.28f, 0.48f };
            return cd[Mathf.Clamp(stepIdx, 0, cd.Length - 1)];
        }
        if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            float[] cd = { 0.19f, 0.19f, 0.22f, 0.24f, 0.46f };
            return cd[Mathf.Clamp(stepIdx, 0, cd.Length - 1)];
        }
        float[] legCd = { 0.30f, 0.30f, 0.38f, 0.56f };
        return legCd[Mathf.Clamp(stepIdx, 0, legCd.Length - 1)];
    }

    private float GetStyleDamageMult(int stepIdx, bool isBlackFlame, bool isHolyArmor)
    {
        if (skillTheme == SwordSkillTheme.BasicWhirlwind)
        {
            float[] m = { 1.0f, 1.25f, 1.95f };
            return m[Mathf.Clamp(stepIdx, 0, m.Length - 1)];
        }
        if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            if (isBlackFlame && blackFlameComboDamageMults != null && stepIdx < blackFlameComboDamageMults.Length)
                return blackFlameComboDamageMults[stepIdx];
            float[] m = { 0.95f, 1.15f, 1.40f, 1.65f, 2.65f };
            return m[Mathf.Clamp(stepIdx, 0, m.Length - 1)];
        }
        if (isHolyArmor && holyArmorComboDamageMults != null && stepIdx < holyArmorComboDamageMults.Length)
            return holyArmorComboDamageMults[stepIdx];
        float[] legM = { 1.20f, 1.50f, 1.95f, 3.10f };
        return legM[Mathf.Clamp(stepIdx, 0, legM.Length - 1)];
    }

    private float GetStyleLungeSpeed(int stepIdx)
    {
        if (skillTheme == SwordSkillTheme.BasicWhirlwind)
        {
            float[] l = { 1.6f, 2.2f, 6.4f };
            return l[Mathf.Clamp(stepIdx, 0, l.Length - 1)];
        }
        if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            float[] l = { 2.6f, 2.2f, 7.6f, 3.0f, 4.4f };
            return l[Mathf.Clamp(stepIdx, 0, l.Length - 1)];
        }
        float[] legL = { 2.4f, 3.2f, 4.5f, 5.2f };
        return legL[Mathf.Clamp(stepIdx, 0, legL.Length - 1)];
    }

    private float GetStyleShake(int stepIdx)
    {
        if (skillTheme == SwordSkillTheme.BasicWhirlwind)
        {
            float[] s = { 0.0f, 0.12f, 0.72f };
            return s[Mathf.Clamp(stepIdx, 0, s.Length - 1)];
        }
        if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            float[] s = { 0.08f, 0.12f, 0.32f, 0.48f, 1.05f };
            return s[Mathf.Clamp(stepIdx, 0, s.Length - 1)];
        }
        float[] legS = { 0.18f, 0.28f, 0.65f, 1.30f };
        return legS[Mathf.Clamp(stepIdx, 0, legS.Length - 1)];
    }

    public float GetLastAttackCooldown()
    {
        return GetStyleCooldown(lastAttackStepIndex);
    }

    public void Attack()
    {
        int comboLen = GetComboLength();
        if (Time.time - lastAttackTime > comboResetWindow || currentComboIndex >= comboLen)
        {
            currentComboIndex = 0;
        }

        int stepIdx = currentComboIndex;
        lastAttackStepIndex = stepIdx;
        lastAttackTime = Time.time;
        currentComboIndex = (currentComboIndex + 1) % comboLen;

        Vector2 attackDir = PlayerController.Instance != null
            ? PlayerController.Instance.GetAimDirection()
            : Vector2.right;
        activeAttackDir = attackDir;
        RotateWeaponToDirection(attackDir);

        int baseDamage = weaponInfo != null ? weaponInfo.weaponDamage : 20;
        bool isBlackFlameActive = blackFlameRemaining > 0f;
        bool isHolyArmorActive = holyArmorRemaining > 0f;
        float dmgMult = GetStyleDamageMult(stepIdx, isBlackFlameActive, isHolyArmorActive);

        int stepDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * dmgMult));
        damageSource?.SetDamage(stepDamage);
        if (isBlackFlameActive || isHolyArmorActive)
        {
            if (weaponCollider != null)
            {
                weaponCollider.localScale = Vector3.one * (weaponColliderScale * (1.15f + stepIdx * 0.08f));
            }
            damageSource?.SetHitCallback(isHolyArmorActive ? (System.Action<GameObject>)ApplyHolyBurnToTarget : ApplyBlackFlameToTarget);
        }
        else
        {
            if (weaponCollider != null) weaponCollider.localScale = Vector3.one * weaponColliderScale;
            damageSource?.ClearHitCallback();
        }

        PlayerController.Instance?.TriggerAttackAnimation(GetAnimStepForCombo(stepIdx), attackDir);

        bool anyUltForm = isBlackFlameActive || isHolyArmorActive;
        float lungeSpeed = GetStyleLungeSpeed(stepIdx) + (anyUltForm ? 1.1f : 0f);
        float lungeDur = stepIdx < comboLungeDurations.Length ? comboLungeDurations[stepIdx] : 0.11f;
        PlayerController.Instance?.ApplyAttackLunge(lungeSpeed, lungeDur, attackDir);

        float delay = skillTheme == SwordSkillTheme.EpicDarkFlame
            ? 0.055f
            : (stepIdx < comboActiveDelays.Length ? comboActiveDelays[stepIdx] : 0.08f);
        float duration = stepIdx < comboActiveDurations.Length ? comboActiveDurations[stepIdx] : 0.18f;
        float shakeForce = GetStyleShake(stepIdx) + (anyUltForm ? (0.2f + stepIdx * 0.12f) : 0f);

        if (colliderRoutine != null) StopCoroutine(colliderRoutine);
        colliderRoutine = StartCoroutine(WeaponColliderWindowRoutine(delay, duration, shakeForce, stepIdx, attackDir, stepDamage, isBlackFlameActive, isHolyArmorActive));
    }

    private IEnumerator WeaponColliderWindowRoutine(float delay, float duration, float shakeForce, int stepIdx, Vector2 attackDir, int stepDamage, bool isBlackFlame = false, bool isHolyArmor = false)
    {
        if (weaponCollider == null) yield break;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        // Toggle off/on in case a chained combo starts cleanly
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.gameObject.SetActive(true);

        Vector3 playerOrigin = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        if (skillTheme == SwordSkillTheme.LegendaryHoly)
        {
            SwordCombatVfx.PlayExcaliburStep(stepIdx, playerOrigin, attackDir, stepDamage, isHolyArmor);
            if (isHolyArmor)
            {
                SpawnHolyArmorAttackVfx(attackDir, stepIdx);
                EmitHolyArmorParticles(transform.position + (Vector3)(attackDir.normalized * 1.05f), 18 + stepIdx * 10, true);
            }
            else
            {
                EmitHolyBurst(attackDir, stepIdx);
            }
        }
        else if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            SwordCombatVfx.PlayDualCutlassStep(stepIdx, playerOrigin, attackDir, stepDamage, isBlackFlame);
            if (isBlackFlame)
            {
                SpawnBlackFlameAttackVfx(attackDir, stepIdx);
                EmitBlackFlameParticles(transform.position + (Vector3)(attackDir.normalized * 1.0f), 20 + stepIdx * 12, true);
            }
        }
        else
        {
            SwordCombatVfx.PlayBasicSwordStep(stepIdx, playerOrigin, attackDir, stepDamage);
        }
        if (shakeForce > 0f && ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(shakeForce);
        }
        yield return new WaitForSeconds(duration);
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.localScale = Vector3.one * weaponColliderScale;
        damageSource?.ClearHitCallback();
        colliderRoutine = null;
    }

    private void EmitHolyBurst(Vector2 dir, int stepIdx)
    {
        if (holyBurstParticles == null) return;
        int count = (comboParticleBurstCounts != null && stepIdx < comboParticleBurstCounts.Length)
            ? comboParticleBurstCounts[stepIdx]
            : 20;

        Vector2 forward = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector2 origin = (Vector2)transform.position + forward * 0.95f;
        bool isFinisher = stepIdx == 4;
        float baseAngle = Mathf.Atan2(forward.y, forward.x);

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            if (isFinisher)
            {
                // Sanctuary ring + descending/ascending heavenly light pillar motes
                bool pillarParticle = i % 3 == 0;
                if (pillarParticle)
                {
                    float ox = Random.Range(-0.45f, 0.45f);
                    float oy = Random.Range(-0.2f, 2.2f);
                    ep.position = new Vector3(origin.x + ox, origin.y + oy, 0f);
                    ep.velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(1.8f, 4.6f), 0f);
                    ep.startSize = Random.Range(0.28f, 0.65f);
                }
                else
                {
                    float ringAng = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                    Vector2 radial = new Vector2(Mathf.Cos(ringAng), Mathf.Sin(ringAng));
                    ep.position = new Vector3(origin.x + radial.x * 0.35f, origin.y + radial.y * 0.2f, 0f);
                    ep.velocity = new Vector3(radial.x * Random.Range(2.4f, 5.2f), radial.y * Random.Range(1.4f, 3.2f), 0f);
                    ep.startSize = Random.Range(0.24f, 0.56f);
                }
                ep.startColor = (i % 2 == 0)
                    ? new Color(1f, 0.98f, 0.84f, 1f)
                    : new Color(1f, 0.82f, 0.28f, 1f);
            }
            else
            {
                float spread = stepIdx == 1 ? 1.15f : (stepIdx == 3 ? 0.85f : 1.0f);
                float ang = baseAngle + Random.Range(-spread, spread);
                Vector2 vDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float speed = Random.Range(1.6f, 4.2f + stepIdx * 0.4f);
                ep.position = new Vector3(origin.x + vDir.x * Random.Range(0f, 0.35f), origin.y + vDir.y * Random.Range(0f, 0.35f), 0f);
                ep.velocity = new Vector3(vDir.x * speed, vDir.y * speed + Random.Range(0.2f, 0.9f), 0f);
                ep.startSize = Random.Range(0.20f, 0.48f);
                ep.startColor = (i % 3 == 0)
                    ? new Color(1f, 0.99f, 0.88f, 1f)
                    : (i % 3 == 1 ? new Color(1f, 0.88f, 0.40f, 1f) : new Color(0.84f, 0.97f, 1f, 0.95f));
            }
            ep.startLifetime = Random.Range(0.35f, 0.72f);
            holyBurstParticles.Emit(ep, 1);
        }
    }

    public void DoneAttackingAnimEvent()
    {
        if (weaponCollider != null) weaponCollider.gameObject.SetActive(false);
    }

    public void SwingUpFlipAnimEvent()
    {
        if (slashAnim == null) return;
        slashAnim.gameObject.transform.rotation = Quaternion.Euler(-180, 0, 0);

        if (PlayerController.Instance.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }

    public void SwingDownFlipAnimEvent()
    {
        if (slashAnim == null) return;
        slashAnim.gameObject.transform.rotation = Quaternion.Euler(0, 0, 0);

        if (PlayerController.Instance.FacingLeft)
        {
            slashAnim.GetComponent<SpriteRenderer>().flipX = true;
        }
    }

    private void FacePlayerDirection()
    {
        if (PlayerController.Instance == null || ActiveWeapon.Instance == null || weaponCollider == null) return;
        Vector2 dir = colliderRoutine != null ? activeAttackDir : PlayerController.Instance.GetAimDirection();
        RotateWeaponToDirection(dir);
    }

    private void RotateWeaponToDirection(Vector2 dir)
    {
        if (ActiveWeapon.Instance == null || weaponCollider == null || dir.sqrMagnitude <= 0.0001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        ActiveWeapon.Instance.transform.rotation = rot;
        weaponCollider.transform.rotation = rot;
    }

    public SkillInfo GetSkillQInfo()
    {
        bool ultActive = UltimateActiveRemaining > 0.05f;
        Sprite iconToUse = (ultActive && ultFormSkillQIcon != null) ? ultFormSkillQIcon : skillQIcon;
        string qName;
        Color qCol;
        if (skillTheme == SwordSkillTheme.LegendaryHoly)
        {
            qName = ultActive ? "Seraph Judgment" : "Holy Light";
            qCol = ultActive ? new Color(1f, 0.96f, 0.55f, 1f) : new Color(1f, 0.90f, 0.35f, 1f);
        }
        else if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            qName = ultActive ? "Black Flame Slash" : "Dark Slash";
            qCol = ultActive ? new Color(0.95f, 0.24f, 0.62f, 1f) : new Color(0.72f, 0.28f, 0.96f, 1f);
        }
        else
        {
            qName = "Heavy Slash";
            qCol = new Color(0.45f, 0.92f, 1f, 1f);
        }
        return new SkillInfo
        {
            skillName = qName,
            cooldown = heavySlashCooldown,
            energyCost = 0f,
            energyGain = heavySlashEnergyGain,
            icon = iconToUse,
            accentColor = qCol
        };
    }

    public SkillInfo GetSkillEInfo()
    {
        string eName = skillTheme == SwordSkillTheme.LegendaryHoly
            ? "Holy Armor"
            : (skillTheme == SwordSkillTheme.EpicDarkFlame ? "Black Flame" : "Spinning Whirlwind");
        Color eCol = skillTheme == SwordSkillTheme.LegendaryHoly
            ? new Color(1f, 0.90f, 0.32f, 1f)
            : (skillTheme == SwordSkillTheme.EpicDarkFlame ? new Color(0.88f, 0.18f, 0.56f, 1f) : new Color(1f, 0.85f, 0.30f, 1f));
        return new SkillInfo
        {
            skillName = eName,
            cooldown = whirlwindCooldown,
            energyCost = whirlwindEnergyCost,
            energyGain = 0f,
            icon = skillEIcon,
            accentColor = eCol
        };
    }

    public bool CanUseSkillQ() => enableSkills && whirlwindRoutine == null;

    public bool CanUseSkillE()
    {
        if (!enableSkills || whirlwindRoutine != null) return false;
        return PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy + 0.01f >= whirlwindEnergyCost;
    }

    public void UseSkillQ()
    {
        if (!CanUseSkillQ()) return;

        if (skillTheme == SwordSkillTheme.LegendaryHoly && holyArmorRemaining <= 0.05f)
        {
            PlayerHealth.Instance?.HealPercentOfMaxHealth(holyLightHealPercent);
            PlayerHealth.Instance?.GrantShieldEqualToMaxHealth();
            Vector2 faceDir = PlayerController.Instance != null ? PlayerController.Instance.GetAimDirection() : Vector2.right;
            PlayerController.Instance?.TriggerSkillQAnimation(faceDir);
            Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
            SwordCombatVfx.PlaySkillQVfx(SwordSkillTheme.LegendaryHoly, p, faceDir, false);
            EmitHolyArmorParticles(p + new Vector3(0f, 0.15f, 0f), 32, true);
            if (ScreenShakeManager.Instance != null)
            {
                ScreenShakeManager.Instance.ShakeScreen(0.55f);
            }
            return;
        }

        // Q is a single-hit skill; keep combo reset so it never advances the 5-hit chain
        currentComboIndex = 0;
        lastAttackStepIndex = 0;
        lastAttackTime = -999f;

        Vector2 attackDir = PlayerController.Instance != null
            ? PlayerController.Instance.GetAimDirection()
            : Vector2.right;
        activeAttackDir = attackDir;
        RotateWeaponToDirection(attackDir);

        int baseDamage = weaponInfo != null ? weaponInfo.weaponDamage : 20;
        bool isHolyJudgment = skillTheme == SwordSkillTheme.LegendaryHoly && holyArmorRemaining > 0.05f;
        bool isBlackFlameSlash = skillTheme == SwordSkillTheme.EpicDarkFlame && blackFlameRemaining > 0.05f;
        float mult = isHolyJudgment ? 3.6f : (isBlackFlameSlash ? 3.4f : heavySlashDamageMult);
        int heavyDamage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * mult));
        damageSource?.SetDamage(heavyDamage);

        if (isHolyJudgment)
        {
            PlayerHealth.Instance?.HealPercentOfMaxHealth(holyLightHealPercent);
            PlayerHealth.Instance?.GrantShieldEqualToMaxHealth();
            damageSource?.SetHitCallback(ApplyHolyBurnToTarget);
        }
        else if (isBlackFlameSlash)
        {
            damageSource?.SetHitCallback(t => { ApplyDarknessPoisonToTarget(t); ApplyBlackFlameToTarget(t); });
        }
        else if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            damageSource?.SetHitCallback(ApplyDarknessPoisonToTarget);
        }
        else
        {
            damageSource?.ClearHitCallback();
        }

        if (weaponCollider != null)
        {
            weaponCollider.localScale = Vector3.one * (isHolyJudgment || isBlackFlameSlash ? heavySlashColliderScale * 1.18f : heavySlashColliderScale);
        }

        PlayerController.Instance?.TriggerSkillQAnimation(attackDir);
        PlayerController.Instance?.ApplyAttackLunge(isHolyJudgment || isBlackFlameSlash ? 6.8f : 5.5f, 0.16f, attackDir);

        if (colliderRoutine != null) StopCoroutine(colliderRoutine);
        colliderRoutine = StartCoroutine(HeavySlashRoutine(attackDir));
    }

    public void UseSkillE()
    {
        if (skillTheme == SwordSkillTheme.LegendaryHoly)
        {
            holyArmorRemaining = holyArmorDuration;
            holyArmorAuraTimer = 0f;
            ActiveWeapon.Instance?.ResetSkillQCooldown();
            if (PlayerHealth.Instance != null)
            {
                int bonusHp = Mathf.Max(1, Mathf.RoundToInt(PlayerHealth.Instance.MaxHealth * holyArmorBonusMaxHpPercent));
                PlayerHealth.Instance.SetBonusMaxHealth(bonusHp);
                PlayerHealth.Instance.GrantShieldEqualToMaxHealth();
            }
            if (holyArmorAnimatorOverride != null)
            {
                PlayerController.Instance?.SetWeaponAnimatorOverride(holyArmorAnimatorOverride);
            }
            Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
            SwordCombatVfx.PlaySkillEVfx(SwordSkillTheme.LegendaryHoly, p);
            EmitHolyArmorParticles(p + new Vector3(0f, 0.15f, 0f), 45, true);
            if (ScreenShakeManager.Instance != null)
            {
                ScreenShakeManager.Instance.ShakeScreen(0.95f);
            }
            return;
        }

        if (skillTheme == SwordSkillTheme.EpicDarkFlame)
        {
            blackFlameRemaining = blackFlameDuration;
            blackFlameAuraTimer = 0f;
            ActiveWeapon.Instance?.ResetSkillQCooldown();
            if (blackFlameAnimatorOverride != null)
            {
                PlayerController.Instance?.SetWeaponAnimatorOverride(blackFlameAnimatorOverride);
            }
            Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
            SwordCombatVfx.PlaySkillEVfx(SwordSkillTheme.EpicDarkFlame, p);
            EmitBlackFlameParticles(p + new Vector3(0f, 0.1f, 0f), 46, true);
            if (ScreenShakeManager.Instance != null)
            {
                ScreenShakeManager.Instance.ShakeScreen(0.85f);
            }
            return;
        }

        if (whirlwindRoutine != null) StopCoroutine(whirlwindRoutine);
        whirlwindRoutine = StartCoroutine(WhirlwindRoutine());
    }

    private IEnumerator HeavySlashRoutine(Vector2 attackDir)
    {
        if (weaponCollider == null) yield break;
        yield return new WaitForSeconds(0.10f);

        weaponCollider.gameObject.SetActive(false);
        weaponCollider.gameObject.SetActive(true);
        Vector3 pOrigin = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        if (skillTheme == SwordSkillTheme.LegendaryHoly && holyArmorRemaining > 0.05f)
        {
            SwordCombatVfx.PlaySkillQVfx(SwordSkillTheme.LegendaryHoly, pOrigin, attackDir, true);
            EmitHolyArmorParticles(transform.position + (Vector3)(attackDir.normalized * 1.15f), 48, true);
        }
        else if (skillTheme == SwordSkillTheme.EpicDarkFlame && blackFlameRemaining > 0.05f)
        {
            SwordCombatVfx.PlaySkillQVfx(SwordSkillTheme.EpicDarkFlame, pOrigin, attackDir, true);
            EmitBlackFlameParticles(transform.position + (Vector3)(attackDir.normalized * 1.10f), 42, true);
        }
        else
        {
            SwordCombatVfx.PlaySkillQVfx(skillTheme, pOrigin, attackDir, false);
            EmitSkillParticles(transform.position + (Vector3)(attackDir.normalized * 0.95f), heavySlashParticleCount, true);
        }

        if (heavySlashShake > 0f && ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.ShakeScreen(heavySlashShake);
        }

        yield return new WaitForSeconds(0.22f);
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.localScale = Vector3.one * weaponColliderScale;
        damageSource?.ClearHitCallback();
        damageSource?.ResetDamageToWeaponDefault();
        colliderRoutine = null;
    }

    private IEnumerator WhirlwindRoutine()
    {
        PlayerController.Instance?.SetWhirlwindAnimation(true);

        if (whirlwindVfxSprite != null && PlayerController.Instance != null)
        {
            activeWhirlwindVfx = new GameObject("WhirlwindRingVFX");
            activeWhirlwindVfx.transform.SetParent(PlayerController.Instance.transform, false);
            activeWhirlwindVfx.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            activeWhirlwindVfx.transform.localScale = Vector3.one * whirlwindVfxScale;
            var sr = activeWhirlwindVfx.AddComponent<SpriteRenderer>();
            sr.sprite = whirlwindVfxSprite;
            sr.sortingOrder = 15;
            sr.color = whirlwindVfxColor;

            // Attach spinning sword blade at the leading edge (angle 0) just like Juggernaut's Blade Fury
            var swordSr = GetComponent<SpriteRenderer>();
            if (swordSr != null && swordSr.sprite != null)
            {
                var bladeObj = new GameObject("WhirlwindSwordBlade");
                bladeObj.transform.SetParent(activeWhirlwindVfx.transform, false);
                bladeObj.transform.localPosition = new Vector3(0.68f, 0.02f, 0f);
                bladeObj.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                bladeObj.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                var bladeSr = bladeObj.AddComponent<SpriteRenderer>();
                bladeSr.sprite = swordSr.sprite;
                bladeSr.sortingOrder = 16;
                bladeSr.color = Color.white;
            }
        }

        int baseDamage = weaponInfo != null ? weaponInfo.weaponDamage : 20;
        float dps = baseDamage * whirlwindDpsMultiplier;
        int tickDamage = Mathf.Max(1, Mathf.RoundToInt(dps * whirlwindTickInterval));

        float elapsed = 0f;
        float tickTimer = 0f;
        int tickCount = 0;
        while (elapsed < whirlwindDuration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            tickTimer -= dt;

            if (activeWhirlwindVfx != null)
            {
                activeWhirlwindVfx.transform.Rotate(0f, 0f, -920f * dt);
            }

            if (tickTimer <= 0f)
            {
                tickTimer = whirlwindTickInterval;
                DealWhirlwindTickDamage(tickDamage);
                Vector3 center = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
                if (tickCount % 2 == 0) SwordCombatVfx.PlayWhirlwindPulse(center);
                tickCount++;
                EmitSkillParticles(center, whirlwindTickParticleCount, false);
                if (whirlwindTickShake > 0f && ScreenShakeManager.Instance != null)
                {
                    ScreenShakeManager.Instance.ShakeScreen(whirlwindTickShake);
                }
            }

            yield return null;
        }

        if (activeWhirlwindVfx != null)
        {
            Destroy(activeWhirlwindVfx);
            activeWhirlwindVfx = null;
        }

        PlayerController.Instance?.SetWhirlwindAnimation(false);
        whirlwindRoutine = null;
    }

    private void DealWhirlwindTickDamage(int tickDamage)
    {
        Vector2 center = PlayerController.Instance != null
            ? (Vector2)PlayerController.Instance.transform.position
            : (Vector2)transform.position;

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, whirlwindRadius);
        var damagedTargets = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damagedTargets.Contains(col.gameObject)) continue;

            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damagedTargets.Add(col.gameObject);
                enemy.TakeDamage(tickDamage);
                continue;
            }

            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damagedTargets.Add(col.gameObject);
                dummy.TakeDamage(tickDamage);
            }
        }
    }

    private void SpawnHeavySlashVfx(Vector2 dir)
    {
        if (heavySlashVfxSprite == null) return;
        Vector3 origin = (PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position)
            + (Vector3)(dir.normalized * 1.0f);
        var vfxObj = new GameObject("HeavySlashArcVFX");
        vfxObj.transform.position = origin;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        vfxObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        vfxObj.transform.localScale = new Vector3(heavySlashVfxScale, heavySlashVfxScale, 1f);

        var sr = vfxObj.AddComponent<SpriteRenderer>();
        sr.sprite = heavySlashVfxSprite;
        sr.color = heavySlashVfxColor;
        sr.sortingOrder = 16;
        StartCoroutine(FadeAndScaleVfxRoutine(vfxObj, sr, 0.20f, dir.normalized * 1.6f));
    }

    private IEnumerator FadeAndScaleVfxRoutine(GameObject obj, SpriteRenderer sr, float duration, Vector2 driftVel)
    {
        float t = 0f;
        Vector3 startScale = obj.transform.localScale;
        Color baseColor = sr.color;
        while (t < duration && obj != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            obj.transform.position += (Vector3)(driftVel * Time.deltaTime);
            obj.transform.localScale = Vector3.Lerp(startScale, startScale * 1.18f, p);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - p * p));
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }

    private void EmitSkillParticles(Vector3 origin, int count, bool isHeavySlash)
    {
        if (count <= 0) return;
        ParticleSystem ps = holyBurstParticles != null ? holyBurstParticles : EnsureSkillParticleSystem();
        if (ps == null) return;

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float speed = isHeavySlash ? Random.Range(1.6f, 3.4f) : Random.Range(1.4f, 2.8f);
            ep.position = origin + new Vector3(dir.x * 0.2f, dir.y * 0.2f, 0f);
            ep.velocity = new Vector3(dir.x * speed, dir.y * speed, 0f);
            ep.startSize = isHeavySlash ? Random.Range(0.08f, 0.18f) : Random.Range(0.07f, 0.14f);
            ep.startLifetime = isHeavySlash ? Random.Range(0.18f, 0.34f) : Random.Range(0.16f, 0.28f);
            ep.startColor = (i % 2 == 0) ? skillParticleColorA : skillParticleColorB;
            ps.Emit(ep, 1);
        }
    }

    private ParticleSystem EnsureSkillParticleSystem()
    {
        if (skillParticleSystem != null) return skillParticleSystem;
        skillParticleSystem = ParticleVfxFactory.CreateConfiguredParticleSystem(
            "SkillParticleSystem",
            null,
            skillTheme == SwordSkillTheme.EpicDarkFlame ? ParticleShapeKind.FlameWisp : ParticleShapeKind.SharpSpark,
            18
        );
        return skillParticleSystem;
    }

    private void ApplyDarknessPoisonToTarget(GameObject target)
    {
        var receiver = StatusEffectReceiver.GetOrAdd(target);
        receiver?.ApplyDarknessPoison(darknessPoisonDuration, darknessPoisonTickDamage, darknessDefenseReduction);
    }

    private void ApplyBlackFlameToTarget(GameObject target)
    {
        var receiver = StatusEffectReceiver.GetOrAdd(target);
        receiver?.ApplyBlackFlame(blackFlameBurnDuration, blackFlameBurnTickDamage, blackFlameDefenseReduction);
    }

    private void SpawnBlackFlameAttackVfx(Vector2 dir, int stepIdx)
    {
        if (blackFlameSlashVfxSprite == null) return;
        Vector3 origin = (PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position)
            + (Vector3)(dir.normalized * (0.95f + stepIdx * 0.08f));
        var vfxObj = new GameObject($"BlackFlameSlashVFX_Hit{stepIdx + 1}");
        vfxObj.transform.position = origin;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float tilt = (stepIdx == 1) ? 18f : ((stepIdx == 3) ? -22f : 0f);
        vfxObj.transform.rotation = Quaternion.Euler(0f, 0f, angle + tilt);
        float scale = 1.15f + stepIdx * 0.22f;
        vfxObj.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = vfxObj.AddComponent<SpriteRenderer>();
        sr.sprite = blackFlameSlashVfxSprite;
        sr.color = Color.white;
        sr.sortingOrder = 17;
        StartCoroutine(FadeAndScaleVfxRoutine(vfxObj, sr, 0.22f + stepIdx * 0.02f, dir.normalized * (1.8f + stepIdx * 0.35f)));
    }

    private void EmitBlackFlameParticles(Vector3 origin, int count, bool burstOutward)
    {
        if (count <= 0) return;
        ParticleSystem ps = EnsureSkillParticleSystem();
        if (ps == null) return;

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            if (burstOutward)
            {
                float speed = Random.Range(2.2f, 5.4f);
                ep.position = origin + new Vector3(dir.x * 0.25f, dir.y * 0.25f, 0f);
                ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.4f, 1.4f), 0f);
                ep.startSize = Random.Range(0.28f, 0.56f);
                ep.startLifetime = Random.Range(0.28f, 0.52f);
            }
            else
            {
                ep.position = origin + new Vector3(Random.Range(-0.42f, 0.42f), Random.Range(-0.18f, 0.48f), 0f);
                ep.velocity = new Vector3(Random.Range(-0.30f, 0.30f), Random.Range(1.2f, 2.5f), 0f);
                ep.startSize = Random.Range(0.24f, 0.44f);
                ep.startLifetime = Random.Range(0.24f, 0.42f);
            }
            ep.startColor = (i % 3 == 0)
                ? new Color(0.92f, 0.18f, 0.52f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.62f, 0.14f, 0.90f, 0.95f) : new Color(0.08f, 0.04f, 0.12f, 0.96f));
            ps.Emit(ep, 1);
        }
    }

    private void ApplyHolyBurnToTarget(GameObject target)
    {
        var receiver = StatusEffectReceiver.GetOrAdd(target);
        receiver?.ApplyHolyBurn(holyBurnDuration, holyBurnMaxHpPercent, holyIgnoreDefensePercent);
    }

    private void SpawnHolyArmorAttackVfx(Vector2 dir, int stepIdx)
    {
        if (holyArmorSlashVfxSprite == null) return;
        Vector3 origin = (PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position)
            + (Vector3)(dir.normalized * (1.0f + stepIdx * 0.08f));
        var vfxObj = new GameObject($"HolyArmorSlashVFX_Hit{stepIdx + 1}");
        vfxObj.transform.position = origin;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float tilt = (stepIdx == 1) ? 16f : ((stepIdx == 3) ? -20f : 0f);
        vfxObj.transform.rotation = Quaternion.Euler(0f, 0f, angle + tilt);
        float scale = 1.20f + stepIdx * 0.22f;
        vfxObj.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = vfxObj.AddComponent<SpriteRenderer>();
        sr.sprite = holyArmorSlashVfxSprite;
        sr.color = Color.white;
        sr.sortingOrder = 17;
        StartCoroutine(FadeAndScaleVfxRoutine(vfxObj, sr, 0.24f + stepIdx * 0.02f, dir.normalized * (1.9f + stepIdx * 0.35f)));
    }

    private void EmitHolyArmorParticles(Vector3 origin, int count, bool burstOutward)
    {
        if (count <= 0) return;
        ParticleSystem ps = EnsureSkillParticleSystem();
        if (ps == null) return;

        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            if (burstOutward)
            {
                float speed = Random.Range(2.4f, 5.8f);
                ep.position = origin + new Vector3(dir.x * 0.28f, dir.y * 0.28f, 0f);
                ep.velocity = new Vector3(dir.x * speed, dir.y * speed + Random.Range(0.4f, 1.5f), 0f);
                ep.startSize = Random.Range(0.24f, 0.48f);
                ep.startLifetime = Random.Range(0.28f, 0.54f);
            }
            else
            {
                ep.position = origin + new Vector3(Random.Range(-0.48f, 0.48f), Random.Range(-0.15f, 0.55f), 0f);
                ep.velocity = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(1.2f, 2.5f), 0f);
                ep.startSize = Random.Range(0.20f, 0.36f);
                ep.startLifetime = Random.Range(0.24f, 0.42f);
            }
            ep.startColor = (i % 3 == 0)
                ? new Color(1f, 0.98f, 0.85f, 0.98f)
                : ((i % 3 == 1) ? new Color(1f, 0.86f, 0.30f, 0.96f) : new Color(0.70f, 0.94f, 1f, 0.95f));
            ps.Emit(ep, 1);
        }
    }
}
