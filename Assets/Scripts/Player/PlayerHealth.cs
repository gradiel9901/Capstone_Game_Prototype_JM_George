using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerHealth : Singleton<PlayerHealth>
{
    public bool isDead { get; private set; }

    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float knockBackThrustAmount = 10f;
    [SerializeField] private float damageRecoveryTime = 1f;

    private Slider healthSlider;
    private Image shieldFillImage;
    private TMP_Text healthShieldText;
    public int currentHealth;
    public int currentShield { get; private set; }
    public bool IsManaShieldActive { get; private set; }
    public bool IsSkeletonArmorActive { get; private set; }
    public bool IsBloodBathSubmerged { get; private set; }
    public event System.Action OnSkeletonArmorBlockedHit;
    private float manaShieldEnergyPerDamage = 10f;
    private int baseMaxHealth;
    private int bonusMaxHealth = 0;
    public int BonusMaxHealth => bonusMaxHealth;
    public int MaxHealth => maxHealth;
    private bool canTakeDamage = true;
    private Knockback knockback;
    private Flash flash;

    const string HEALTH_SLIDER_TEXT = "Health Slider";
    const string TOWN_TEXT = "GameOver";
    readonly int DEATH_HASH = Animator.StringToHash("Death");

    AudioManager audioManager;

    protected override void Awake()
    {
        base.Awake();
        audioManager = AudioManager.Instance;
        if (audioManager == null)
        {
            GameObject audioObj = GameObject.FindGameObjectWithTag("Audio");
            if (audioObj != null) audioManager = audioObj.GetComponent<AudioManager>();
            if (audioManager == null) audioManager = FindAnyObjectByType<AudioManager>();
        }
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
    }

    private void Start()
    {
        isDead = false;
        baseMaxHealth = maxHealth;
        currentHealth = maxHealth;
        currentShield = 0;

        UpdateHealthSlider();
    }

    public void HealPercentOfMaxHealth(float percent)
    {
        if (isDead) return;
        int healAmt = Mathf.Max(1, Mathf.CeilToInt(maxHealth * percent));
        currentHealth = Mathf.Min(maxHealth, currentHealth + healAmt);
        UpdateHealthSlider();
    }

    public void GrantShieldEqualToMaxHealth()
    {
        if (isDead) return;
        currentShield = maxHealth;
        UpdateHealthSlider();
    }

    public void GrantShieldAmount(int amount)
    {
        if (isDead || amount <= 0) return;
        currentShield = Mathf.Min(maxHealth, currentShield + amount);
        UpdateHealthSlider();
    }

    public void ClearShield()
    {
        if (currentShield <= 0) return;
        currentShield = 0;
        UpdateHealthSlider();
    }

    public void SetBonusMaxHealth(int bonus)
    {
        int clamped = Mathf.Max(0, bonus);
        if (baseMaxHealth <= 0) baseMaxHealth = maxHealth;
        int oldMax = maxHealth;
        maxHealth = baseMaxHealth + clamped;
        int diff = maxHealth - oldMax;
        if (diff > 0)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + diff);
        }
        else if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        if (currentShield > maxHealth) currentShield = maxHealth;
        UpdateHealthSlider();
    }

    private void OnCollisionStay2D(Collision2D other)
    {
        EnemyAI enemy = other.gameObject.GetComponent<EnemyAI>();

        if (enemy)
        {
            TakeDamage(1, other.transform);
        }
    }

    public void HealPlayer()
    {
        HealAmount(1);
    }

    public void HealAmount(int amount)
    {
        if (isDead || amount <= 0) return;
        if (currentHealth < maxHealth)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            UpdateHealthSlider();
        }
    }

    public void SetBloodBathSubmerged(bool submerged)
    {
        IsBloodBathSubmerged = submerged;
    }

    public void SetManaShieldActive(bool active, float energyCostPerDamage = 10f)
    {
        IsManaShieldActive = active;
        manaShieldEnergyPerDamage = Mathf.Max(1f, energyCostPerDamage);
    }

    public void SetSkeletonArmorActive(bool active)
    {
        IsSkeletonArmorActive = active;
    }

    public void GrantTemporaryInvulnerability(float seconds)
    {
        if (seconds <= 0f) return;
        canTakeDamage = false;
        StopCoroutine(nameof(TemporaryInvulnRoutine));
        StartCoroutine(TemporaryInvulnRoutine(seconds));
    }

    private IEnumerator TemporaryInvulnRoutine(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        canTakeDamage = true;
    }

    public void TakeDamage(int damageAmount, Transform hitTransform)
    {
        if (!canTakeDamage || IsBloodBathSubmerged) { return; }

        if (IsSkeletonArmorActive)
        {
            OnSkeletonArmorBlockedHit?.Invoke();
            GrantTemporaryInvulnerability(0.32f);
            return;
        }

        ScreenShakeManager.Instance.ShakeScreen();
        knockback.GetKnockedBack(hitTransform, knockBackThrustAmount);
        StartCoroutine(flash.FlashRoutine());
        canTakeDamage = false;
        int remainingDmg = Mathf.Max(0, damageAmount);

        if (IsManaShieldActive && remainingDmg > 0 && PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy > 0f)
        {
            float energyCost = remainingDmg * manaShieldEnergyPerDamage;
            if (PlayerEnergy.Instance.CurrentEnergy >= energyCost)
            {
                PlayerEnergy.Instance.TryConsumeEnergy(energyCost);
                remainingDmg = 0;
            }
            else
            {
                int partialAbsorb = Mathf.FloorToInt(PlayerEnergy.Instance.CurrentEnergy / manaShieldEnergyPerDamage);
                PlayerEnergy.Instance.TryConsumeEnergy(PlayerEnergy.Instance.CurrentEnergy);
                remainingDmg = Mathf.Max(0, remainingDmg - Mathf.Max(1, partialAbsorb));
            }
        }

        if (currentShield > 0 && remainingDmg > 0)
        {
            int absorbed = Mathf.Min(currentShield, remainingDmg);
            currentShield -= absorbed;
            remainingDmg -= absorbed;
        }
        currentHealth -= remainingDmg;
        StartCoroutine(DamageRecoveryRoutine());
        UpdateHealthSlider();
        CheckIfPlayerDeath();
    }

    private void CheckIfPlayerDeath()
    {
        if (currentHealth <= 0 && !isDead)
        {
            audioManager.PlaySFX(audioManager.death);
            isDead = true;
            Destroy(ActiveWeapon.Instance.gameObject);
            currentHealth = 0;
            GetComponent<Animator>().SetTrigger(DEATH_HASH);
            
            // Reset gold to zero
            EconomyManager.Instance.UpdateDeadGold();

            StartCoroutine(DeathLoadSceneRoutine());
        }
    }


    private IEnumerator DeathLoadSceneRoutine()
    {
        yield return new WaitForSeconds(2f);
        Destroy(gameObject);
        SceneManager.LoadScene(TOWN_TEXT);
    }

    private IEnumerator DamageRecoveryRoutine()
    {
        yield return new WaitForSeconds(damageRecoveryTime);
        canTakeDamage = true;
    }

    private void UpdateHealthSlider()
    {
        if (healthSlider == null)
        {
            GameObject sliderObj = GameObject.Find(HEALTH_SLIDER_TEXT);
            if (sliderObj != null)
                healthSlider = sliderObj.GetComponent<Slider>();
            if (healthSlider == null)
                healthSlider = FindAnyObjectByType<Slider>();
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
            UpdateShieldVisual();
        }
    }

    private void UpdateShieldVisual()
    {
        if (healthSlider == null) return;
        if (shieldFillImage == null && healthSlider.fillRect != null)
        {
            Transform parent = healthSlider.fillRect.parent;
            Transform existing = parent.Find("ShieldFillOverlay");
            if (existing != null)
            {
                shieldFillImage = existing.GetComponent<Image>();
            }
            else
            {
                var go = new GameObject("ShieldFillOverlay", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                shieldFillImage = go.GetComponent<Image>();
                shieldFillImage.sprite = healthSlider.fillRect.GetComponent<Image>()?.sprite;
                shieldFillImage.type = Image.Type.Filled;
                shieldFillImage.fillMethod = Image.FillMethod.Horizontal;
                shieldFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                shieldFillImage.color = new Color(1f, 0.88f, 0.35f, 0.72f);
                shieldFillImage.raycastTarget = false;
            }
        }

        if (shieldFillImage != null)
        {
            shieldFillImage.gameObject.SetActive(currentShield > 0);
            if (currentShield > 0)
            {
                shieldFillImage.fillAmount = Mathf.Clamp01(currentShield / (float)Mathf.Max(1, maxHealth));
            }
        }
    }
}
