using System;
using UnityEngine;

public class PlayerEnergy : Singleton<PlayerEnergy>
{
    public const float DefaultMaxEnergy = 100f;
    public const float HardMaxEnergy = 1000f;

    [SerializeField] private float startingEnergy = 0f;

    public float CurrentEnergy { get; private set; }
    public float CurrentMaxEnergy => GetActiveWeaponMaxEnergy();
    public float NormalizedEnergy => Mathf.Clamp01(CurrentEnergy / Mathf.Max(1f, CurrentMaxEnergy));
    public bool IsFull => CurrentEnergy >= CurrentMaxEnergy - 0.01f;

    public event Action<float, float> OnEnergyChanged;

    protected override void Awake()
    {
        base.Awake();
        CurrentEnergy = Mathf.Clamp(startingEnergy, 0f, HardMaxEnergy);
    }

    private void Start()
    {
        OnEnergyChanged?.Invoke(CurrentEnergy, CurrentMaxEnergy);
    }

    private float GetActiveWeaponMaxEnergy()
    {
        if (ActiveWeapon.Instance != null && ActiveWeapon.Instance.CurrentActiveWeapon is ISkillWeapon sw)
        {
            if (sw.MaxEnergyCapacity > 0f) return sw.MaxEnergyCapacity;
            SkillInfo eInfo = sw.GetSkillEInfo();
            if (eInfo.energyCost > 0f) return eInfo.energyCost;
        }
        return DefaultMaxEnergy;
    }

    public void AddEnergy(float amount)
    {
        if (amount <= 0f) return;
        float cap = CurrentMaxEnergy;
        if (CurrentEnergy > cap) return;
        float next = Mathf.Clamp(CurrentEnergy + amount, 0f, cap);
        if (Mathf.Approximately(next, CurrentEnergy)) return;
        CurrentEnergy = next;
        OnEnergyChanged?.Invoke(CurrentEnergy, cap);
    }

    public bool TryConsumeEnergy(float amount)
    {
        if (amount <= 0f) return true;
        if (CurrentEnergy + 0.01f < amount) return false;
        float cap = CurrentMaxEnergy;
        CurrentEnergy = Mathf.Clamp(CurrentEnergy - amount, 0f, cap);
        OnEnergyChanged?.Invoke(CurrentEnergy, cap);
        return true;
    }

    public void SetEnergy(float amount)
    {
        float cap = CurrentMaxEnergy;
        CurrentEnergy = Mathf.Clamp(amount, 0f, cap);
        OnEnergyChanged?.Invoke(CurrentEnergy, cap);
    }
}
