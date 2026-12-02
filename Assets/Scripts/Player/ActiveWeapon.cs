using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ActiveWeapon : Singleton<ActiveWeapon>
{
    public MonoBehaviour CurrentActiveWeapon { get; private set; }
    public float SkillQCooldownRemaining => skillQCooldownRemaining;
    public float SkillECooldownRemaining => skillECooldownRemaining;

    public void ResetSkillQCooldown()
    {
        skillQCooldownRemaining = 0f;
    }

    [SerializeField] private float normalAttackEnergyGain = 8f;

    private PlayerControls playerControls;
    private float timeBetweenAttacks;

    private bool attackButtonDown, isAttacking = false;
    private float skillQCooldownRemaining = 0f;
    private float skillECooldownRemaining = 0f;
    private float lastWeaponAssignTime = -10f;

    protected override void Awake()
    {
        base.Awake();

        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        if (playerControls == null) playerControls = new PlayerControls();
        playerControls.Enable();
    }

    private void OnDisable()
    {
        try
        {
            playerControls?.Disable();
        }
        catch (System.Exception) { }
    }

    private void Start()
    {
        playerControls.Combat.Attack.started += _ => StartAttacking();
        playerControls.Combat.Attack.canceled += _ => StopAttacking();

        AttackCooldown();
    }

    private void Update()
    {
        if (skillQCooldownRemaining > 0f)
        {
            skillQCooldownRemaining = Mathf.Max(0f, skillQCooldownRemaining - Time.deltaTime);
        }
        if (skillECooldownRemaining > 0f)
        {
            skillECooldownRemaining = Mathf.Max(0f, skillECooldownRemaining - Time.deltaTime);
        }

        HandleSkillInputs();
        Attack();
    }

    private void HandleSkillInputs()
    {
        if (InventoryUI.IsOpen || CurrentActiveWeapon == null) return;
        if (Time.time - lastWeaponAssignTime < 0.15f) return;
        if (!(CurrentActiveWeapon is ISkillWeapon skillWeapon)) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.qKey.wasPressedThisFrame && skillQCooldownRemaining <= 0f && skillWeapon.CanUseSkillQ())
        {
            SkillInfo qInfo = skillWeapon.GetSkillQInfo();
            skillQCooldownRemaining = Mathf.Max(0.1f, qInfo.cooldown);
            skillWeapon.UseSkillQ();
            if (qInfo.energyGain > 0f)
            {
                PlayerEnergy.Instance?.AddEnergy(qInfo.energyGain);
            }
        }

        if (kb.eKey.wasPressedThisFrame && skillECooldownRemaining <= 0f && skillWeapon.CanUseSkillE())
        {
            SkillInfo eInfo = skillWeapon.GetSkillEInfo();
            float cost = eInfo.energyCost;
            if (cost <= 0f || (PlayerEnergy.Instance != null && PlayerEnergy.Instance.TryConsumeEnergy(cost)))
            {
                skillECooldownRemaining = Mathf.Max(0.1f, eInfo.cooldown);
                skillWeapon.UseSkillE();
            }
        }
    }

    public void NewWeapon(MonoBehaviour newWeapon)
    {
        CurrentActiveWeapon = newWeapon;
        lastWeaponAssignTime = Time.time;

        AttackCooldown();
        timeBetweenAttacks = (CurrentActiveWeapon as IWeapon).GetWeaponInfo().weaponCooldown;
    }

    public void WeaponNull()
    {
        CurrentActiveWeapon = null;
    }

    private void AttackCooldown(float customCooldown = -1f)
    {
        isAttacking = true;
        StopAllCoroutines();
        float waitTime = customCooldown > 0f ? customCooldown : timeBetweenAttacks;
        StartCoroutine(TimeBetweenAttacksRoutine(waitTime));
    }

    private IEnumerator TimeBetweenAttacksRoutine(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        isAttacking = false;
    }

    private void StartAttacking()
    {
        attackButtonDown = true;
    }

    private void StopAttacking()
    {
        attackButtonDown = false;
    }

    private void Attack()
    {
        if (InventoryUI.IsOpen) return;
        if (attackButtonDown && !isAttacking && CurrentActiveWeapon)
        {
            (CurrentActiveWeapon as IWeapon).Attack();
            float gain = (CurrentActiveWeapon is ISkillWeapon sw) ? sw.NormalAttackEnergyGain : normalAttackEnergyGain;
            PlayerEnergy.Instance?.AddEnergy(gain);
            float stepCooldown = -1f;
            if (CurrentActiveWeapon is Sword swordWeapon) stepCooldown = swordWeapon.GetLastAttackCooldown();
            else if (CurrentActiveWeapon is Bow bowWeapon) stepCooldown = bowWeapon.GetLastAttackCooldown();
            else if (CurrentActiveWeapon is Staff staffWeapon) stepCooldown = staffWeapon.GetLastAttackCooldown();
            else if (CurrentActiveWeapon is SpiritWalkersStone spiritWeapon) stepCooldown = spiritWeapon.GetLastAttackCooldown();
            AttackCooldown(stepCooldown);
        }
    }
}
