using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SpiritStance
{
    None = 0,
    Tiger = 1,   // Combos 1-2 (Yellow): Increased attack speed + 1 attack counts as 2 hits
    Turtle = 2,  // Combos 3-4 (Green): Shields & heals the player during Turtle stance
    Bear = 3,    // Combos 5-6 (Blue): Breaks enemy shield or stuns if none + increased movement speed
    Phoenix = 4  // Combos 7-8 (Red): Burning aura + attacks burn & slow enemies
}

/// <summary>
/// MYTHICAL WEAPON: Spirit Walker's Stone (Spirit Guard Udyr-inspired 8-Hit Stance Martial Weapon).
/// No Q/E skills — instead features an 8-hit combo cycling through 4 ancient animal spirits,
/// each manifesting a glowing spectral Spirit Avatar behind Vael's back and granting stance-bound powers
/// that cleanly expire the moment the combo switches to the next spirit or resets.
/// </summary>
public class SpiritWalkersStone : MonoBehaviour, IWeapon
{
    [Header("Weapon Data")]
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private RuntimeAnimatorController playerAnimatorOverride;
    [SerializeField] private float weaponColliderScale = 1.38f;
    [SerializeField] private float comboResetWindow = 2.25f;

    [Header("Spirit Back-Avatar Sprites (Optional Override — Auto-Loads from Resources/SpiritWalker)")]
    [SerializeField] private Sprite tigerSpiritSprite;
    [SerializeField] private Sprite turtleSpiritSprite;
    [SerializeField] private Sprite bearSpiritSprite;
    [SerializeField] private Sprite phoenixSpiritSprite;

    [Header("1. Tiger Spirit (Combos 1-2 — Yellow)")]
    [SerializeField] private float tigerAttackCooldown = 0.28f;
    [SerializeField] private float tigerSecondHitDelay = 0.085f;
    [SerializeField] private float tigerSecondHitDamageRatio = 0.75f;

    [Header("2. Turtle Spirit (Combos 3-4 — Green)")]
    [SerializeField] private float turtleAttackCooldown = 0.42f;
    [SerializeField] private float turtleHealPercentPerHit = 0.12f;
    [SerializeField] private float turtleShieldPercentOfMaxHp = 0.35f;

    [Header("3. Bear Spirit (Combos 5-6 — Blue)")]
    [SerializeField] private float bearAttackCooldown = 0.46f;
    [SerializeField] private float bearMoveSpeedMultiplier = 1.40f;
    [SerializeField] private float bearStunDuration = 1.65f;

    [Header("4. Phoenix Spirit (Combos 7-8 — Red)")]
    [SerializeField] private float phoenixAttackCooldown = 0.44f;
    [SerializeField] private float phoenixFinisherCooldown = 0.58f;
    [SerializeField] private float phoenixAuraRadius = 2.85f;
    [SerializeField] private float phoenixAuraTickInterval = 0.38f;
    [SerializeField] private float phoenixBurnDuration = 3.2f;
    [SerializeField] private float phoenixSlowDuration = 2.6f;
    [SerializeField] private float phoenixSlowMultiplier = 0.52f;

    private Transform weaponCollider;
    private DamageSource damageSource;

    private int currentComboIndex = 0; // 0..7
    private int lastStepIndex = 0;
    private float lastAttackTime = -999f;
    private SpiritStance activeStance = SpiritStance.None;
    private float stanceExpireTimer = 0f;

    private Coroutine strikeRoutine;
    private float phoenixAuraTickTimer = 0f;
    private float bearTrailTimer = 0f;
    private GameObject activeTurtleShellObj;
    private GameObject activePhoenixAuraObj;

    // Spirit Guard Udyr-style floating spectral Spirit Avatar behind Vael's back
    private GameObject spiritBackObj;
    private SpriteRenderer spiritBackSr;
    private float spiritAppearAnim = 0f;

    public SpiritStance ActiveStance => activeStance;
    public int CurrentComboStep => lastStepIndex + 1;

    private void OnEnable()
    {
        LoadSpiritSpritesIfNeeded();
        InitializeWeaponSetup();
    }

    private void Start()
    {
        LoadSpiritSpritesIfNeeded();
        InitializeWeaponSetup();
    }

    private void LoadSpiritSpritesIfNeeded()
    {
        if (tigerSpiritSprite == null)   tigerSpiritSprite   = Resources.Load<Sprite>("SpiritWalker/SpiritBack_Tiger");
        if (turtleSpiritSprite == null)  turtleSpiritSprite  = Resources.Load<Sprite>("SpiritWalker/SpiritBack_Turtle");
        if (bearSpiritSprite == null)    bearSpiritSprite    = Resources.Load<Sprite>("SpiritWalker/SpiritBack_Bear");
        if (phoenixSpiritSprite == null) phoenixSpiritSprite = Resources.Load<Sprite>("SpiritWalker/SpiritBack_Phoenix");
    }

    private void InitializeWeaponSetup()
    {
        if (PlayerController.Instance == null) return;
        weaponCollider = PlayerController.Instance.GetWeaponCollider();
        if (weaponCollider != null)
        {
            damageSource = weaponCollider.GetComponent<DamageSource>();
            weaponCollider.localScale = Vector3.one * weaponColliderScale;
            weaponCollider.gameObject.SetActive(false);
        }
        if (playerAnimatorOverride != null)
            PlayerController.Instance.SetWeaponAnimatorOverride(playerAnimatorOverride);
    }

    private void OnDisable()
    {
        if (strikeRoutine != null)
        {
            StopCoroutine(strikeRoutine);
            strikeRoutine = null;
        }
        ExitCurrentStance();
        DestroySpiritBackAvatar();

        if (weaponCollider != null)
        {
            weaponCollider.gameObject.SetActive(false);
            weaponCollider.localScale = Vector3.one;
        }
        damageSource?.ClearHitCallback();
        damageSource?.ResetDamageToWeaponDefault();

        bool anotherOverrider = ActiveWeapon.Instance != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != null
            && ActiveWeapon.Instance.CurrentActiveWeapon != (MonoBehaviour)this;
        if (!anotherOverrider)
        {
            PlayerController.Instance?.SetWeaponAnimatorOverride(null);
        }
    }

    public WeaponInfo GetWeaponInfo() => weaponInfo;

    public float GetLastAttackCooldown()
    {
        return lastStepIndex switch
        {
            0 or 1 => tigerAttackCooldown,
            2 or 3 => turtleAttackCooldown,
            4 or 5 => bearAttackCooldown,
            6 => phoenixAttackCooldown,
            _ => phoenixFinisherCooldown
        };
    }

    private void Update()
    {
        if (activeStance != SpiritStance.None)
        {
            stanceExpireTimer -= Time.deltaTime;
            if (stanceExpireTimer <= 0f)
            {
                ExitCurrentStance();
                currentComboIndex = 0;
            }
            else
            {
                UpdateSpiritBackAvatarVisual();
                if (activeStance == SpiritStance.Turtle && activeTurtleShellObj != null)
                {
                    float pulse = 1.0f + 0.08f * Mathf.Sin(Time.time * 7.5f);
                    activeTurtleShellObj.transform.localScale = Vector3.one * (0.95f * pulse);
                }
                else if (activeStance == SpiritStance.Bear)
                {
                    UpdateBearSprintTrail();
                }
                else if (activeStance == SpiritStance.Phoenix)
                {
                    UpdatePhoenixBurningAura();
                }
            }
        }
    }

    public void Attack()
    {
        if (Time.time - lastAttackTime > comboResetWindow)
        {
            currentComboIndex = 0;
        }

        int stepIdx = currentComboIndex; // 0..7
        lastStepIndex = stepIdx;
        lastAttackTime = Time.time;
        currentComboIndex = (currentComboIndex + 1) % 8;

        SpiritStance targetStance = GetStanceForStep(stepIdx);
        if (targetStance != activeStance)
        {
            SwitchStance(targetStance);
        }
        else
        {
            // Refresh stance duration and pulse spirit avatar
            stanceExpireTimer = comboResetWindow;
            spiritAppearAnim = 0.25f;
        }

        Vector2 dir = PlayerController.Instance != null
            ? PlayerController.Instance.GetAimDirection()
            : Vector2.right;
        RotateWeaponToDirection(dir);

        // Map each Spirit Stance cleanly to its dedicated unarmed Spirit Martial Arts animation!
        // ComboStep 1 = Tiger, 2 = Turtle, 3 = Bear, 4 = Phoenix, 5 = Phoenix Finisher
        int animStep = targetStance switch
        {
            SpiritStance.Tiger   => 1,
            SpiritStance.Turtle  => 2,
            SpiritStance.Bear    => 3,
            SpiritStance.Phoenix => (stepIdx == 7 ? 5 : 4),
            _ => 1
        };
        PlayerController.Instance?.TriggerAttackAnimation(animStep, dir);

        float lungeSpd = targetStance switch
        {
            SpiritStance.Tiger   => 4.2f,
            SpiritStance.Turtle  => 2.2f,
            SpiritStance.Bear    => 6.2f,
            SpiritStance.Phoenix => (stepIdx == 7 ? 5.0f : 3.4f),
            _ => 2.5f
        };
        PlayerController.Instance?.ApplyAttackLunge(lungeSpd, 0.11f, dir);

        if (strikeRoutine != null) StopCoroutine(strikeRoutine);
        strikeRoutine = StartCoroutine(ExecuteSpiritStrikeRoutine(stepIdx, targetStance, dir));
    }

    private static SpiritStance GetStanceForStep(int stepIdx)
    {
        if (stepIdx <= 1) return SpiritStance.Tiger;
        if (stepIdx <= 3) return SpiritStance.Turtle;
        if (stepIdx <= 5) return SpiritStance.Bear;
        return SpiritStance.Phoenix;
    }

    private void SwitchStance(SpiritStance newStance)
    {
        ExitCurrentStance();
        activeStance = newStance;
        stanceExpireTimer = comboResetWindow;

        Vector3 pPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        ShowSpiritBackAvatar(newStance);

        // Apply stance-bound buff (cleared immediately in ExitCurrentStance!)
        switch (newStance)
        {
            case SpiritStance.Tiger:
                // Tiger: Attack speed boost is handled via tigerAttackCooldown while in combos 1-2
                break;

            case SpiritStance.Turtle:
                // Turtle: Protective emerald shield + translucent emerald carapace aura around Vael
                if (PlayerHealth.Instance != null)
                {
                    int shieldAmt = Mathf.Max(1, Mathf.CeilToInt(PlayerHealth.Instance.MaxHealth * turtleShieldPercentOfMaxHp));
                    PlayerHealth.Instance.GrantShieldAmount(shieldAmt);
                }
                SpawnTurtleShellFollow(pPos);
                SpawnTimedSpiritFx("Spirit_Turtle_Shield", pPos + new Vector3(0f, 0.15f, 0f), Vector2.right, 1.05f, false, 1.55f, 1.25f);
                break;

            case SpiritStance.Bear:
                // Bear: Increased movement speed + brutal sapphire stomp shockwave!
                bearTrailTimer = 0.05f;
                PlayerController.Instance?.SetBonusMoveSpeedMultiplier(bearMoveSpeedMultiplier);
                SpawnTimedSpiritFx("Spirit_Bear_Blunt", pPos + new Vector3(0f, 0.12f, 0f), Vector2.right, 0.95f, false, 1.35f, 0.75f);
                break;

            case SpiritStance.Phoenix:
                // Phoenix: Blazing burning aura around Vael while in Phoenix stance!
                phoenixAuraTickTimer = 0.05f;
                SpawnPhoenixAuraFollow(pPos);
                SpawnTimedSpiritFx("Spirit_Phoenix_Vortex", pPos + new Vector3(0f, 0.15f, 0f), Vector2.right, 0.95f, false, 1.35f, 0.85f);
                break;
        }
    }

    private void ExitCurrentStance()
    {
        if (activeStance == SpiritStance.None) return;

        // Cleanly remove the expiring spirit's buff!
        switch (activeStance)
        {
            case SpiritStance.Turtle:
                PlayerHealth.Instance?.ClearShield();
                if (activeTurtleShellObj != null)
                {
                    Destroy(activeTurtleShellObj);
                    activeTurtleShellObj = null;
                }
                break;

            case SpiritStance.Bear:
                PlayerController.Instance?.SetBonusMoveSpeedMultiplier(1f);
                break;

            case SpiritStance.Phoenix:
                if (activePhoenixAuraObj != null)
                {
                    Destroy(activePhoenixAuraObj);
                    activePhoenixAuraObj = null;
                }
                break;
        }

        activeStance = SpiritStance.None;
        if (spiritBackObj != null) spiritBackObj.SetActive(false);
    }

    private IEnumerator ExecuteSpiritStrikeRoutine(int stepIdx, SpiritStance stance, Vector2 dir)
    {
        if (weaponCollider == null) yield break;
        yield return new WaitForSeconds(stance == SpiritStance.Tiger ? 0.04f : 0.065f);

        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 45;
        Vector3 pPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        Vector3 hitOrigin = pPos + new Vector3(0f, 0.25f, 0f);

        switch (stance)
        {
            case SpiritStance.Tiger:
            {
                // 1 attack counts as 2 rapid feral strikes!
                int firstDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * (stepIdx == 1 ? 1.15f : 1.0f)));
                int secondDmg = Mathf.Max(1, Mathf.RoundToInt(firstDmg * tigerSecondHitDamageRatio));

                // Strike 1
                SpawnTimedSpiritFx(stepIdx == 0 ? "Spirit_Tiger_Claw" : "Spirit_Tiger_Flurry",
                    hitOrigin + (Vector3)(dir * 0.55f), dir, 1.05f, true, 1.75f, 0.65f);
                yield return PulseColliderHit(firstDmg, 1.25f, 0.055f, target =>
                {
                    if (target != null)
                        SpawnTimedSpiritFx("Spirit_Tiger_Claw", target.transform.position + new Vector3(0f, 0.2f, 0f), dir, 0.62f, true, 2.0f, 0.45f);
                });

                yield return new WaitForSeconds(tigerSecondHitDelay);

                // Strike 2 (Tiger Double-Hit!)
                pPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
                hitOrigin = pPos + new Vector3(0f, 0.25f, 0f);
                SpawnTimedSpiritFx("Spirit_Tiger_Claw",
                    hitOrigin + (Vector3)(dir * 0.65f), dir, 1.12f, true, 1.85f, 0.65f);
                if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.22f);
                yield return PulseColliderHit(secondDmg, 1.32f, 0.065f, target =>
                {
                    if (target != null)
                        MagicCastVfx.SpawnImpactBurst(target.transform.position + new Vector3(0f, 0.2f, 0f), new Color(1f, 0.88f, 0.28f, 1f), Color.white, 8, ParticleShapeKind.SharpSpark);
                });
                break;
            }

            case SpiritStance.Turtle:
            {
                // Turtle: Protective emerald carapace ward + soothing vitality ring (NO flowers/swords!)
                if (PlayerHealth.Instance != null)
                {
                    PlayerHealth.Instance.HealPercentOfMaxHealth(turtleHealPercentPerHit);
                    int shieldAmt = Mathf.Max(1, Mathf.CeilToInt(PlayerHealth.Instance.MaxHealth * (turtleShieldPercentOfMaxHp * 0.5f)));
                    PlayerHealth.Instance.GrantShieldAmount(shieldAmt);
                }
                int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * (stepIdx == 3 ? 1.35f : 1.15f)));
                SpawnTimedSpiritFx("Spirit_Turtle_Shield", pPos + new Vector3(0f, 0.10f, 0f), dir, 0.95f, false, 1.45f, 1.05f);
                SpawnTimedSpiritFx("Spirit_Turtle_Ward", pPos + new Vector3(0f, 0.02f, 0f), dir, stepIdx == 3 ? 1.12f : 0.92f, false, 1.35f, 0.85f);
                if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.28f);
                yield return PulseColliderHit(dmg, 1.45f, 0.16f, null);
                break;
            }

            case SpiritStance.Bear:
            {
                // Bear: Unyielding brute force — crushing blunt impact & ground-cracking slam!
                int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * (stepIdx == 5 ? 1.85f : 1.50f)));
                SpawnTimedSpiritFx(stepIdx == 4 ? "Spirit_Bear_Blunt" : "Spirit_Bear_Smash",
                    hitOrigin + (Vector3)(dir * 0.85f), dir, stepIdx == 5 ? 1.08f : 0.96f, false, 1.40f, 1.15f);
                SwordCombatVfx.TriggerHitStop(stepIdx == 5 ? 0.068f : 0.045f, 0.08f);
                if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(stepIdx == 5 ? 0.95f : 0.55f);

                yield return PulseColliderHit(dmg, 1.55f, 0.16f, target =>
                {
                    if (target == null) return;
                    var eh = target.GetComponent<EnemyHealth>();
                    if (eh != null && eh.TryBreakShield())
                    {
                        SpawnTimedSpiritFx("Spirit_Bear_Stun", target.transform.position + new Vector3(0f, 0.2f, 0f), Vector2.right, 0.95f, false, 1.45f, 0.75f);
                    }
                    else
                    {
                        StatusEffectReceiver.GetOrAdd(target)?.ApplyStun(bearStunDuration);
                    }
                });
                break;
            }

            case SpiritStance.Phoenix:
            {
                // Phoenix: Forward sweeping cone of crimson-gold Phoenix fire + swirling fire vortex on Hit 8!
                bool isFinisher = stepIdx == 7;
                int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * (isFinisher ? 2.65f : 1.75f)));
                int burnTickDmg = Mathf.Max(4, Mathf.RoundToInt(baseDmg * 0.35f));

                float[] coneAngles = isFinisher ? new[] { -26f, 0f, 26f } : new[] { -18f, 18f };
                for (int i = 0; i < coneAngles.Length; i++)
                {
                    Vector2 cDir = (Vector2)(Quaternion.Euler(0f, 0f, coneAngles[i]) * dir);
                    float dist = isFinisher ? (1.30f + (i == 1 ? 0.50f : 0f)) : 1.15f;
                    SpawnTimedSpiritFx("Spirit_Phoenix_Breath",
                        hitOrigin + (Vector3)(cDir * dist), cDir, isFinisher ? 0.88f : 0.70f, false, 1.65f, 0.90f);
                }

                if (isFinisher)
                {
                    SpawnTimedSpiritFx("Spirit_Phoenix_Vortex", hitOrigin + (Vector3)(dir * 1.40f), Vector2.right, 1.15f, false, 1.35f, 0.95f);
                    SpawnTimedSpiritFx("Spirit_Phoenix_Aura", hitOrigin + (Vector3)(dir * 1.15f), Vector2.right, 1.22f, false, 1.40f, 0.85f);
                    SwordCombatVfx.TriggerHitStop(0.085f, 0.06f);
                }
                if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(isFinisher ? 1.25f : 0.50f);

                yield return PulseColliderHit(dmg, isFinisher ? 1.95f : 1.65f, 0.18f, target =>
                {
                    if (target == null) return;
                    var status = StatusEffectReceiver.GetOrAdd(target);
                    status?.ApplyFireBurn(phoenixBurnDuration, burnTickDmg);
                    status?.ApplySlow(phoenixSlowDuration, phoenixSlowMultiplier);
                });
                break;
            }
        }

        strikeRoutine = null;
    }

    private static GameObject SpawnTimedSpiritFx(string prefabName, Vector3 pos, Vector2 dir, float scale, bool rotateToDir, float speedMult, float maxLifetime)
    {
        var go = SwordCombatVfx.SpawnPixelFx(prefabName, pos, dir, scale, rotateToDir, speedMult);
        if (go != null && maxLifetime > 0.05f)
        {
            Destroy(go, maxLifetime);
        }
        return go;
    }

    private IEnumerator PulseColliderHit(int damage, float colliderScaleMult, float activeDuration, System.Action<GameObject> onHit)
    {
        if (weaponCollider == null) yield break;
        damageSource?.SetDamage(damage);
        if (onHit != null) damageSource?.SetHitCallback(onHit);
        else damageSource?.ClearHitCallback();

        weaponCollider.localScale = Vector3.one * (weaponColliderScale * colliderScaleMult);
        weaponCollider.gameObject.SetActive(false);
        weaponCollider.gameObject.SetActive(true);
        yield return new WaitForSeconds(activeDuration);
        if (weaponCollider != null)
        {
            weaponCollider.gameObject.SetActive(false);
            weaponCollider.localScale = Vector3.one * weaponColliderScale;
        }
        damageSource?.ClearHitCallback();
    }

    private void SpawnTurtleShellFollow(Vector3 pos)
    {
        if (activeTurtleShellObj != null) Destroy(activeTurtleShellObj);
        if (PlayerController.Instance == null) return;
        activeTurtleShellObj = new GameObject("SpiritGuard_TurtleShellAura");
        activeTurtleShellObj.transform.SetParent(PlayerController.Instance.transform, false);
        activeTurtleShellObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        var sr = activeTurtleShellObj.AddComponent<SpriteRenderer>();
        sr.sprite = MagicCastVfx.GetProceduralOrbSprite();
        sr.color = new Color(0.22f, 0.94f, 0.56f, 0.30f);
        sr.sortingOrder = 15;
    }

    private void UpdateBearSprintTrail()
    {
        bearTrailTimer -= Time.deltaTime;
        if (bearTrailTimer > 0f || PlayerController.Instance == null) return;
        bearTrailTimer = 0.14f;
        Vector3 footPos = PlayerController.Instance.transform.position + new Vector3(0f, 0.05f, 0f);
        MagicCastVfx.SpawnImpactBurst(footPos, new Color(0.32f, 0.72f, 1f, 0.95f), Color.white, 4, ParticleShapeKind.SharpSpark);
    }

    private void SpawnPhoenixAuraFollow(Vector3 pos)
    {
        if (activePhoenixAuraObj != null) Destroy(activePhoenixAuraObj);
        activePhoenixAuraObj = SwordCombatVfx.SpawnPixelFx("Spirit_Phoenix_Aura", pos + new Vector3(0f, 0.1f, 0f), Vector2.right, 1.18f, false, 1.15f);
        if (activePhoenixAuraObj != null && PlayerController.Instance != null)
        {
            activePhoenixAuraObj.transform.SetParent(PlayerController.Instance.transform, false);
            activePhoenixAuraObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            // Disable auto-destroy on the attached aura while Phoenix stance is active
            var oneShot = activePhoenixAuraObj.GetComponent<PixelFxOneShot>();
            if (oneShot != null) Destroy(oneShot);
        }
    }

    private void UpdatePhoenixBurningAura()
    {
        phoenixAuraTickTimer -= Time.deltaTime;
        if (phoenixAuraTickTimer > 0f || PlayerController.Instance == null) return;
        phoenixAuraTickTimer = phoenixAuraTickInterval;

        Vector2 center = PlayerController.Instance.transform.position;
        int baseDmg = weaponInfo != null ? weaponInfo.weaponDamage : 45;
        int auraDmg = Mathf.Max(3, Mathf.RoundToInt(baseDmg * 0.40f));
        int burnTick = Mathf.Max(3, Mathf.RoundToInt(baseDmg * 0.30f));

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, phoenixAuraRadius);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || !damaged.Add(col.gameObject)) continue;
            var eh = col.GetComponent<EnemyHealth>();
            var dt = col.GetComponent<DummyTarget>();
            if (eh == null && dt == null) continue;

            if (eh != null) eh.TakeStatusTickDamage(auraDmg);
            else if (dt != null) dt.TakeDamage(auraDmg);

            var status = StatusEffectReceiver.GetOrAdd(col.gameObject);
            status?.ApplyFireBurn(phoenixBurnDuration, burnTick);
            status?.ApplySlow(phoenixSlowDuration, phoenixSlowMultiplier);
        }
    }

    // =========================================================================
    // SPIRIT GUARD UDYR-STYLE SPECTRAL SPIRIT BEHIND VAEL'S BACK
    // =========================================================================

    private void ShowSpiritBackAvatar(SpiritStance stance)
    {
        if (PlayerController.Instance == null) return;
        if (spiritBackObj == null)
        {
            spiritBackObj = new GameObject("SpiritGuard_BackAvatar");
            spiritBackObj.transform.SetParent(PlayerController.Instance.transform, false);
            spiritBackSr = spiritBackObj.AddComponent<SpriteRenderer>();
        }

        Sprite spr = stance switch
        {
            SpiritStance.Tiger   => tigerSpiritSprite,
            SpiritStance.Turtle  => turtleSpiritSprite,
            SpiritStance.Bear    => bearSpiritSprite,
            SpiritStance.Phoenix => phoenixSpiritSprite,
            _ => null
        };
        if (spr == null)
        {
            spiritBackObj.SetActive(false);
            return;
        }

        spiritBackSr.sprite = spr;
        var playerSr = PlayerController.Instance.GetComponent<SpriteRenderer>();
        if (playerSr != null)
        {
            spiritBackSr.sortingLayerID = playerSr.sortingLayerID;
            spiritBackSr.sortingOrder = playerSr.sortingOrder - 1; // Rises majestically behind Vael's back!
        }
        else
        {
            spiritBackSr.sortingOrder = 4;
        }

        spiritBackObj.SetActive(true);
        spiritAppearAnim = 0f;
        UpdateSpiritBackAvatarVisual();
    }

    private void UpdateSpiritBackAvatarVisual()
    {
        if (spiritBackObj == null || !spiritBackObj.activeSelf || spiritBackSr == null) return;

        spiritAppearAnim = Mathf.Min(1f, spiritAppearAnim + Time.deltaTime * 5.5f);
        float ease = 1f - (1f - spiritAppearAnim) * (1f - spiritAppearAnim);
        float bob = Mathf.Sin(Time.time * 4.5f) * 0.08f;
        float fadeOut = stanceExpireTimer < 0.35f ? Mathf.Clamp01(stanceExpireTimer / 0.35f) : 1f;

        float baseScale = activeStance == SpiritStance.Phoenix ? 1.55f : 1.30f;
        float scale = Mathf.Lerp(baseScale * 0.65f, baseScale, ease);
        spiritBackObj.transform.localPosition = new Vector3(0f, 0.72f + bob, 0f);
        spiritBackObj.transform.localScale = new Vector3(scale, scale, 1f);

        Color tint = activeStance switch
        {
            SpiritStance.Tiger   => new Color(1.00f, 0.90f, 0.35f, 0.86f * ease * fadeOut),
            SpiritStance.Turtle  => new Color(0.35f, 1.00f, 0.62f, 0.86f * ease * fadeOut),
            SpiritStance.Bear    => new Color(0.42f, 0.80f, 1.00f, 0.88f * ease * fadeOut),
            SpiritStance.Phoenix => new Color(1.00f, 0.42f, 0.25f, 0.90f * ease * fadeOut),
            _ => Color.clear
        };
        spiritBackSr.color = tint;
    }

    private void DestroySpiritBackAvatar()
    {
        if (spiritBackObj != null)
        {
            Destroy(spiritBackObj);
            spiritBackObj = null;
            spiritBackSr = null;
        }
    }

    private void RotateWeaponToDirection(Vector2 dir)
    {
        if (ActiveWeapon.Instance == null || weaponCollider == null || dir.sqrMagnitude <= 0.0001f) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        ActiveWeapon.Instance.transform.rotation = rot;
        weaponCollider.transform.rotation = rot;
    }
}
