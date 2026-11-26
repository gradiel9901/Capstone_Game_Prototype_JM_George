using UnityEngine;

public class DamageSource : MonoBehaviour
{
    private int damageAmount;
    private bool hasCustomDamage = false;
    private System.Action<GameObject> onHitTarget;

    private void Start()
    {
        if (!hasCustomDamage)
        {
            ResetDamageToWeaponDefault();
        }
    }

    public void SetDamage(int amount)
    {
        damageAmount = amount;
        hasCustomDamage = true;
    }

    public void SetHitCallback(System.Action<GameObject> callback)
    {
        onHitTarget = callback;
    }

    public void ClearHitCallback()
    {
        onHitTarget = null;
    }

    public void ResetDamageToWeaponDefault()
    {
        hasCustomDamage = false;
        if (ActiveWeapon.Instance != null && ActiveWeapon.Instance.CurrentActiveWeapon is IWeapon weapon)
        {
            damageAmount = weapon.GetWeaponInfo().weaponDamage;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 🔹 1. Handle Enemies
        EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damageAmount);
            onHitTarget?.Invoke(other.gameObject);
            return;
        }

        // 🔹 2. Handle Training Dummy
        DummyTarget dummy = other.GetComponent<DummyTarget>();
        if (dummy != null)
        {
            dummy.TakeDamage(damageAmount);
            onHitTarget?.Invoke(other.gameObject);
            return;
        }
    }
}
