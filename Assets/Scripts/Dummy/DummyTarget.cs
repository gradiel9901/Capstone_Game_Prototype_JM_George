using UnityEngine;
using TMPro;

public class DummyTarget : MonoBehaviour
{
    [Header("Dummy Settings")]
    [SerializeField] private int maxHealth = 1000;
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material hitMaterial;
    [SerializeField] private float hitFlashTime = 0.1f;

    [Header("Floating Damage")]
    [SerializeField] private TMP_Text floatingTextPrefab;
    [SerializeField] private Transform floatingTextSpawnPoint;

    private int currentHealth;
    public int MaxHealth => Mathf.Max(1, maxHealth);
    private SpriteRenderer spriteRenderer;
    private float flashTimer;

    // 🧊 Reference to Warrior (Quest Giver)
    [SerializeField] private NPCInteraction warriorNPC;

    private void Start()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && defaultMaterial != null)
            spriteRenderer.material = defaultMaterial;
    }

    private void Update()
    {
        if (flashTimer > 0)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0 && spriteRenderer != null)
                spriteRenderer.material = defaultMaterial;
        }
    }

    public void TakeDamage(int damage)
    {
        var status = GetComponent<StatusEffectReceiver>();
        int finalDamage = status != null ? status.ModifyIncomingDamage(damage) : damage;
        ApplyDummyDamage(finalDamage, Color.white);
    }

    public void TakeStatusTickDamage(int damage, Color textColor)
    {
        ApplyDummyDamage(Mathf.Max(1, damage), textColor);
    }

    public void TakeTrueDamage(int trueDamage, Color textColor)
    {
        ApplyDummyDamage(Mathf.Max(1, trueDamage), textColor);
    }

    private void ApplyDummyDamage(int finalDamage, Color textColor)
    {
        currentHealth -= finalDamage;
        if (spriteRenderer != null && hitMaterial != null)
        {
            spriteRenderer.material = hitMaterial;
            flashTimer = hitFlashTime;
        }

        ShowFloatingText(finalDamage, textColor);

        // Report to Warrior Quest
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.AdvanceObjective(QuestType.RequirementQuest, "Dummy", finalDamage);
        }

        if (warriorNPC != null)
        {
            warriorNPC.RegisterDamage(finalDamage);
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterDummyDamage(finalDamage);
        }

        if (currentHealth <= 0)
        {
            currentHealth = maxHealth; // Reset for testing
        }
    }

    private void ShowFloatingText(int damage, Color color)
    {
        if (floatingTextPrefab != null)
        {
            TMP_Text floatText = Instantiate(floatingTextPrefab, floatingTextSpawnPoint.position, Quaternion.identity, transform);
            floatText.text = damage.ToString();
            floatText.color = color;
            Destroy(floatText.gameObject, 1f);
        }
    }
}
