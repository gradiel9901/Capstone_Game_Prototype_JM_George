using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillHUD : MonoBehaviour
{
    public static SkillHUD Instance { get; private set; }

    [Header("Root")]
    [SerializeField] private GameObject hudRoot;

    [Header("Q - Weapon Skill")]
    [SerializeField] private Image qIconImage;
    [SerializeField] private Image qCooldownFill;
    [SerializeField] private TMP_Text qCooldownText;
    [SerializeField] private Image qBorderImage;

    [Header("E - Weapon Mastery (Ultimate)")]
    [SerializeField] private Image eIconImage;
    [SerializeField] private Image eEnergyRingFill;
    [SerializeField] private Image eReadyGlowImage;
    [SerializeField] private Image eCooldownFill;
    [SerializeField] private TMP_Text eCooldownText;
    [SerializeField] private TMP_Text eEnergyText;

    [Header("Attack & Dash (Bottom-Right Action Cluster)")]
    [SerializeField] private GameObject qSlotRoot;
    [SerializeField] private GameObject eSlotRoot;
    [SerializeField] private Image attackIconImage;
    [SerializeField] private Image attackBorderImage;
    [SerializeField] private Sprite attackSwordSprite;
    [SerializeField] private Sprite attackBowSprite;
    [SerializeField] private Sprite attackStaffSprite;
    [SerializeField] private Image dashIconImage;
    [SerializeField] private Image dashBorderImage;
    [SerializeField] private Image dashCooldownFill;

    [Header("Colors")]
    [SerializeField] private Color chargingRingColor = new Color(0.30f, 0.88f, 1.0f, 1.0f);
    [SerializeField] private Color readyRingColor = new Color(1.0f, 0.84f, 0.28f, 1.0f);
    [SerializeField] private Color qReadyBorderColor = Color.white;
    [SerializeField] private Color qCooldownBorderColor = new Color(0.65f, 0.65f, 0.65f, 0.85f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        var activeWeapon = ActiveWeapon.Instance != null ? ActiveWeapon.Instance.CurrentActiveWeapon : null;
        var skillWeapon = activeWeapon as ISkillWeapon;

        if (hudRoot != null && hudRoot != gameObject)
        {
            hudRoot.SetActive(!InventoryUI.IsOpen && PlayerController.Instance != null);
        }

        if (InventoryUI.IsOpen) return;

        UpdateAttackSlot(activeWeapon);
        UpdateDashSlot(activeWeapon);

        if (qSlotRoot != null) qSlotRoot.SetActive(skillWeapon != null);
        if (eSlotRoot != null) eSlotRoot.SetActive(skillWeapon != null);
        if (skillWeapon == null) return;

        UpdateQSlot(skillWeapon.GetSkillQInfo(), skillWeapon.IsSkillQActive);
        UpdateESlot(
            skillWeapon.GetSkillEInfo(),
            skillWeapon.UltimateActiveRemaining,
            skillWeapon.UltimateActiveDuration,
            skillWeapon.UltimateActiveLabel
        );
    }

    private void UpdateAttackSlot(MonoBehaviour activeWeapon)
    {
        if (attackIconImage != null)
        {
            Sprite sp = attackSwordSprite;
            if (activeWeapon is Bow && attackBowSprite != null) sp = attackBowSprite;
            else if (activeWeapon is Staff && attackStaffSprite != null) sp = attackStaffSprite;
            else if (activeWeapon is Sword && attackSwordSprite != null) sp = attackSwordSprite;

            if (sp != null) attackIconImage.sprite = sp;
            attackIconImage.preserveAspect = true;

            bool pressingJ = UnityEngine.InputSystem.Keyboard.current != null &&
                             UnityEngine.InputSystem.Keyboard.current.jKey.isPressed;
            bool pressingMouse = UnityEngine.InputSystem.Mouse.current != null &&
                                 UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
            float targetScale = (pressingJ || pressingMouse) ? 0.90f : 1.0f;
            attackIconImage.transform.localScale = Vector3.Lerp(
                attackIconImage.transform.localScale,
                Vector3.one * targetScale,
                Time.unscaledDeltaTime * 18f
            );
            attackIconImage.color = activeWeapon != null ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.7f);
        }

        if (attackBorderImage != null)
        {
            attackBorderImage.color = activeWeapon != null
                ? Color.white
                : new Color(0.65f, 0.65f, 0.65f, 0.75f);
        }
    }

    private void UpdateDashSlot(MonoBehaviour activeWeapon)
    {
        int stamina = Stamina.Instance != null ? Stamina.Instance.CurrentStamina : 0;
        bool isBloodBath = activeWeapon is Bow bow && bow.IsBloodSoakedActive;
        bool canDash = stamina > 0 || isBloodBath;
        bool isSubmerged = PlayerController.Instance != null && PlayerController.Instance.IsSubmergedBloodBath;

        if (dashIconImage != null)
        {
            dashIconImage.preserveAspect = true;
            dashIconImage.color = isSubmerged
                ? new Color(0.98f, 0.25f, 0.35f, 1f)
                : (canDash ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.75f));

            bool pressingDash = UnityEngine.InputSystem.Keyboard.current != null &&
                                UnityEngine.InputSystem.Keyboard.current.kKey.isPressed;
            float dashScale = pressingDash ? 0.90f : 1.0f;
            dashIconImage.transform.localScale = Vector3.Lerp(
                dashIconImage.transform.localScale,
                Vector3.one * dashScale,
                Time.unscaledDeltaTime * 18f
            );
        }

        if (dashBorderImage != null)
        {
            dashBorderImage.color = isBloodBath
                ? new Color(1.0f, 0.38f, 0.42f, 1f)
                : (canDash ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.85f));
        }

        if (dashCooldownFill != null)
        {
            dashCooldownFill.gameObject.SetActive(!canDash);
            if (!canDash) dashCooldownFill.fillAmount = 1f;
        }
    }

    private void UpdateQSlot(SkillInfo qInfo, bool isSkillActive)
    {
        if (qIconImage != null)
        {
            qIconImage.sprite = qInfo.icon;
            qIconImage.enabled = qInfo.icon != null;
            qIconImage.preserveAspect = true;
        }

        float cdRem = ActiveWeapon.Instance != null ? ActiveWeapon.Instance.SkillQCooldownRemaining : 0f;
        float cdDur = Mathf.Max(0.01f, qInfo.cooldown);
        bool onCooldown = cdRem > 0.01f;

        if (qCooldownFill != null)
        {
            qCooldownFill.gameObject.SetActive(onCooldown);
            qCooldownFill.fillAmount = onCooldown ? Mathf.Clamp01(cdRem / cdDur) : 0f;
        }

        if (qCooldownText != null)
        {
            qCooldownText.gameObject.SetActive(onCooldown);
            if (onCooldown) qCooldownText.text = cdRem.ToString("0.0");
        }

        if (qIconImage != null)
        {
            qIconImage.color = onCooldown ? new Color(0.45f, 0.45f, 0.52f, 0.85f) : Color.white;
        }

        if (qBorderImage != null)
        {
            qBorderImage.color = isSkillActive
                ? new Color(0.45f, 0.96f, 1f, 1f)
                : (onCooldown ? qCooldownBorderColor : qReadyBorderColor);
        }

        if (qCooldownText != null && isSkillActive && !onCooldown)
        {
            qCooldownText.gameObject.SetActive(true);
            qCooldownText.text = "ON";
            qCooldownText.color = new Color(0.55f, 0.96f, 1f, 1f);
        }
        else if (qCooldownText != null && !onCooldown)
        {
            qCooldownText.color = Color.white;
        }
    }

    private void UpdateESlot(SkillInfo eInfo, float buffRemaining, float buffDuration, string buffLabel)
    {
        if (eIconImage != null)
        {
            eIconImage.sprite = eInfo.icon;
            eIconImage.enabled = eInfo.icon != null;
            eIconImage.preserveAspect = true;
        }

        float energy = PlayerEnergy.Instance != null ? PlayerEnergy.Instance.CurrentEnergy : 0f;
        float maxCap = PlayerEnergy.Instance != null
            ? PlayerEnergy.Instance.CurrentMaxEnergy
            : (eInfo.energyCost > 0f ? eInfo.energyCost : PlayerEnergy.DefaultMaxEnergy);
        float cost = eInfo.energyCost > 0f ? eInfo.energyCost : maxCap;
        float energyNorm = Mathf.Clamp01(energy / Mathf.Max(1f, maxCap));
        bool zeroCostUltimate = eInfo.energyCost <= 0f;
        bool hasEnergy = zeroCostUltimate || (energy + 0.01f >= cost);
        bool isFullBar = energy + 0.01f >= maxCap;
        bool buffActive = buffRemaining > 0.05f;

        float cdRem = ActiveWeapon.Instance != null ? ActiveWeapon.Instance.SkillECooldownRemaining : 0f;
        float cdDur = Mathf.Max(0.01f, eInfo.cooldown);
        bool onCooldown = cdRem > 0.01f;

        Color activeColor = eInfo.accentColor.a > 0.1f ? eInfo.accentColor : readyRingColor;

        if (eEnergyRingFill != null)
        {
            float dur = Mathf.Max(0.1f, buffDuration);
            eEnergyRingFill.fillAmount = buffActive ? Mathf.Clamp01(buffRemaining / dur) : energyNorm;
            eEnergyRingFill.color = buffActive
                ? activeColor
                : (isFullBar ? readyRingColor : (zeroCostUltimate ? activeColor : chargingRingColor));
        }

        if (eReadyGlowImage != null)
        {
            bool showGlow = buffActive || (hasEnergy && !onCooldown);
            eReadyGlowImage.gameObject.SetActive(showGlow);
            if (showGlow)
            {
                float pulse = 0.62f + 0.38f * Mathf.Sin(Time.unscaledTime * 5.2f);
                Color glowCol = (buffActive || zeroCostUltimate) ? activeColor : readyRingColor;
                eReadyGlowImage.color = new Color(glowCol.r, glowCol.g, glowCol.b, pulse);
            }
        }

        if (eCooldownFill != null)
        {
            eCooldownFill.gameObject.SetActive(onCooldown && !buffActive);
            eCooldownFill.fillAmount = onCooldown ? Mathf.Clamp01(cdRem / cdDur) : 0f;
        }

        if (eCooldownText != null)
        {
            eCooldownText.gameObject.SetActive(onCooldown && !buffActive);
            if (onCooldown) eCooldownText.text = cdRem.ToString("0.0");
        }

        if (eEnergyText != null)
        {
            eEnergyText.gameObject.SetActive(buffActive || !onCooldown);
            if (buffActive)
            {
                string tag = string.IsNullOrEmpty(buffLabel) ? "ACT" : buffLabel;
                eEnergyText.text = $"{tag} {buffRemaining:0.0}";
                eEnergyText.color = Color.Lerp(activeColor, Color.white, 0.35f);
            }
            else if (!onCooldown)
            {
                eEnergyText.text = zeroCostUltimate
                    ? $"{Mathf.FloorToInt(energy)}/{Mathf.FloorToInt(maxCap)}"
                    : (isFullBar ? "RDY" : $"{Mathf.FloorToInt(energy)}/{Mathf.FloorToInt(maxCap)}");
                eEnergyText.color = isFullBar ? readyRingColor : new Color(0.75f, 0.94f, 1f, 0.95f);
            }
        }

        if (eIconImage != null)
        {
            if (buffActive)
                eIconImage.color = Color.white;
            else if (onCooldown)
                eIconImage.color = new Color(0.40f, 0.40f, 0.48f, 0.85f);
            else if (!hasEnergy)
                eIconImage.color = new Color(0.62f, 0.66f, 0.75f, 0.88f);
            else
                eIconImage.color = Color.white;
        }
    }
}
