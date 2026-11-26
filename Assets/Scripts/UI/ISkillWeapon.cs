using System;
using UnityEngine;

[Serializable]
public struct SkillInfo
{
    public string skillName;
    public float cooldown;
    public float energyCost;
    public float energyGain;
    public Sprite icon;
    public Color accentColor;
}

public interface ISkillWeapon
{
    SkillInfo GetSkillQInfo();
    SkillInfo GetSkillEInfo();
    bool CanUseSkillQ();
    bool CanUseSkillE();
    void UseSkillQ();
    void UseSkillE();
    float NormalAttackEnergyGain { get; }
    float UltimateActiveRemaining { get; }
    float UltimateActiveDuration { get; }
    string UltimateActiveLabel { get; }
    bool IsSkillQActive => false;
    float MaxEnergyCapacity => 0f;
}
