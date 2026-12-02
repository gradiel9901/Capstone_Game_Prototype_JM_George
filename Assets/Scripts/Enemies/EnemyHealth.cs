using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;
    [SerializeField] private GameObject deathVFXPrefab;
    [SerializeField] private float knockBackThrust = 15f;

    public int currentHealth;
    public int currentShield;
    public int MaxHealth => Mathf.Max(1, startingHealth);
    private Knockback knockback;
    private Flash flash;
    private bool isDead = false;

    public bool TryBreakShield()
    {
        if (currentShield <= 0) return false;
        currentShield = 0;
        if (flash != null) StartCoroutine(flash.FlashRoutine());
        return true;
    }

    private void Awake()
    {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        currentHealth = startingHealth;
    }

    private void Start()
    {
        currentHealth = startingHealth;
    }

    public void TakeDamage(int damage)
    {
        if (GetComponent<CorruptedBoarAI>() != null)
            CorruptedBoarAI.AlertAllBoarsToPlayer();

        var status = GetComponent<StatusEffectReceiver>();
        int finalDamage = status != null ? status.ModifyIncomingDamage(damage) : damage;
        currentHealth -= finalDamage;
        if (knockback != null && PlayerController.Instance != null)
            knockback.GetKnockedBack(PlayerController.Instance.transform, knockBackThrust);
        if (flash != null)
            StartCoroutine(flash.FlashRoutine());
        StartCoroutine(CheckDetectDeathRoutine());
    }

    public void TakeStatusTickDamage(int damage)
    {
        if (currentHealth <= 0) return;
        if (GetComponent<CorruptedBoarAI>() != null)
            CorruptedBoarAI.AlertAllBoarsToPlayer();
        currentHealth -= Mathf.Max(1, damage);
        if (flash != null) StartCoroutine(flash.FlashRoutine());
        StartCoroutine(CheckDetectDeathRoutine());
    }

    public void TakeTrueDamage(int trueDamage)
    {
        if (currentHealth <= 0) return;
        if (GetComponent<CorruptedBoarAI>() != null)
            CorruptedBoarAI.AlertAllBoarsToPlayer();
        currentHealth -= Mathf.Max(1, trueDamage);
        if (flash != null) StartCoroutine(flash.FlashRoutine());
        StartCoroutine(CheckDetectDeathRoutine());
    }

    private IEnumerator CheckDetectDeathRoutine()
    {
        float wait = flash != null ? flash.GetRestoreMatTime() : 0.05f;
        yield return new WaitForSeconds(wait);
        DetectDeath();
    }

    public void DetectDeath()
    {
        if (isDead) return;
        if (currentHealth <= 0)
        {
            isDead = true;
            ShadowArmyManager.EnsureInstance().OnEnemyKilled(gameObject, transform.position, startingHealth);
            if (deathVFXPrefab != null)
                Instantiate(deathVFXPrefab, transform.position, Quaternion.identity);
            var spawner = GetComponent<PickUpSpawner>();
            if (spawner != null) spawner.DropItems();

            // 🔹 Notify MMO Quest Manager and GameManager
            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.AdvanceObjective(QuestType.EnemyExtermination, gameObject.name, 1);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterEnemyKill();
            }

            // 🔹 Notify any active quest givers
            NPCInteraction[] npcs = FindObjectsByType<NPCInteraction>();
            foreach (NPCInteraction npc in npcs)
            {
                npc.RegisterEnemyKill();
            }

            Destroy(gameObject);
        }
    }
}
