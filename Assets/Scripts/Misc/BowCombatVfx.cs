using UnityEngine;

/// <summary>
/// Tiered PixelFX VFX controller for all three Bows:
/// - Basic Bow: Vaelwood Ranger (wind wake, crisp shot flash, blazing fire-fan)
/// - Epic Bow: Silver-Bolt Demon Hunter (silver muzzle flashes, mana surge, exorcise smite, Demon Hour plasma blasts & hex sigil)
/// - Legendary Bow: Weeping Goddess Mireth & Blood-Soaked Sovereign (emerald thorns, blooming sanctuary, animated root snares,
///   crimson blood-shotgun volleys, scythe-reap arcs, grasping blood hands, life-steal impacts, and blood-bath eruptions)
/// </summary>
public static class BowCombatVfx
{
    private static GameObject Spawn(string prefabName, Vector3 pos, Vector2 dir, float scale, bool rotateToDir, float speedMult = 1f)
    {
        return SwordCombatVfx.SpawnPixelFx(prefabName, pos, dir, scale, rotateToDir, speedMult);
    }

    // =========================================================================
    // 1. BASIC BOW — Vaelwood Ranger
    // =========================================================================

    public static void PlayBasicShotVfx(int stepIdx, Vector3 muzzlePos, Vector2 dir)
    {
        if (stepIdx == 2 || stepIdx == 4)
        {
            float s = stepIdx == 4 ? 0.88f : 0.65f;
            Spawn("Bow_Basic_ShotFlash", muzzlePos + (Vector3)(dir.normalized * 0.25f), dir, s, true, 1.55f);
            if (stepIdx == 4) SwordCombatVfx.TriggerHitStop(0.032f, 0.14f);
        }
    }

    public static void PlayBasicRollVfx(Vector3 playerPos, Vector2 rollDir)
    {
        Spawn("Bow_Basic_RollWind", playerPos + new Vector3(0f, 0.2f, 0f), rollDir, 0.95f, true, 1.50f);
    }

    public static void PlayBasicFireFanVfx(Vector3 muzzlePos, Vector2 dir)
    {
        Spawn("Bow_Basic_FireFan", muzzlePos + (Vector3)(dir.normalized * 0.2f), dir, 0.95f, true, 1.45f);
        SwordCombatVfx.TriggerHitStop(0.042f, 0.12f);
    }

    // =========================================================================
    // 2. EPIC BOW — Silver-Bolt Demon Hunter & Demon Hour
    // =========================================================================

    public static void PlayEpicShotVfx(int stepIdx, Vector3 muzzlePos, Vector2 dir, bool inDemonHour)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        if (inDemonHour)
        {
            float s = 0.82f + stepIdx * 0.10f;
            Spawn("Bow_Epic_DemonMuzzle", muzzlePos + (Vector3)(d * 0.22f), d, s, true, 1.60f);
            if (stepIdx == 4)
            {
                Spawn("Bow_Epic_DemonBlastImpact", muzzlePos + (Vector3)(d * 0.65f), d, 0.72f, false, 1.75f);
                SwordCombatVfx.TriggerHitStop(0.048f, 0.10f);
            }
        }
        else
        {
            float s = 0.72f + stepIdx * 0.08f;
            Spawn("Bow_Epic_MuzzleFlash", muzzlePos + (Vector3)(d * 0.18f), d, s, true, 1.65f);
            if (stepIdx == 4)
            {
                Spawn("Bow_Epic_SilverSurge", muzzlePos + (Vector3)(d * 0.35f), d, 0.68f, false, 1.75f);
                SwordCombatVfx.TriggerHitStop(0.038f, 0.12f);
            }
        }
    }

    public static void PlayEpicSilverSurgeVfx(Vector3 playerPos)
    {
        Spawn("Bow_Epic_SilverSurge", playerPos + new Vector3(0f, 0.25f, 0f), Vector2.right, 1.05f, false, 1.45f);
        SwordCombatVfx.TriggerHitStop(0.040f, 0.14f);
    }

    public static void PlayEpicDemonHourUltVfx(Vector3 playerPos)
    {
        Vector3 c = playerPos + new Vector3(0f, 0.20f, 0f);
        Spawn("Bow_Epic_DemonSigil", c, Vector2.right, 1.08f, false, 1.45f);
        Spawn("Bow_Epic_DemonBlastImpact", c, Vector2.right, 0.92f, false, 1.55f);
        SwordCombatVfx.TriggerHitStop(0.065f, 0.08f);
    }

    public static void PlayEpicTargetHitVfx(Vector3 targetPos, bool exorciseTriggered, bool inDemonHour)
    {
        Vector3 p = targetPos + new Vector3(0f, 0.15f, 0f);
        if (exorciseTriggered)
        {
            Spawn("Bow_Epic_ExorciseSmite", p, Vector2.right, 0.88f, false, 1.65f);
            SwordCombatVfx.TriggerHitStop(0.052f, 0.10f);
        }
        else if (inDemonHour)
        {
            Spawn("Bow_Epic_DemonBlastImpact", p, Vector2.right, 0.62f, false, 1.80f);
        }
    }

    // =========================================================================
    // 3. LEGENDARY BOW — Weeping Goddess Mireth & Blood-Soaked Sovereign
    // =========================================================================

    public static void PlayLegendaryShotVfx(int stepIdx, Vector3 muzzlePos, Vector2 dir, bool inBloodSoaked)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        if (inBloodSoaked)
        {
            // Blistering Crimson Sovereign dual-crossbow volleys
            float s = 0.85f + stepIdx * 0.10f;
            Spawn("Bow_Leg_BloodMuzzle", muzzlePos + (Vector3)(d * 0.22f), d, s, true, 1.65f);

            if (stepIdx == 1 || stepIdx == 3)
            {
                Spawn("Bow_Leg_BloodHands", muzzlePos + (Vector3)(d * 0.95f), d, 0.72f, false, 1.75f);
            }
            if (stepIdx == 2)
            {
                Spawn("Bow_Leg_BloodSlash", muzzlePos + (Vector3)(d * 0.55f), d, 0.95f, true, 1.65f);
            }
            if (stepIdx == 4)
            {
                Spawn("Bow_Leg_BloodSlash", muzzlePos + (Vector3)(d * 0.65f), d, 1.18f, true, 1.50f);
                Spawn("Bow_Leg_BloodExplosion", muzzlePos + (Vector3)(d * 1.15f), d, 0.85f, false, 1.65f);
                Spawn("Bow_Leg_BloodTendrils", muzzlePos + (Vector3)(d * 1.45f), d, 0.88f, false, 1.60f);
                SwordCombatVfx.TriggerHitStop(0.068f, 0.07f);
            }
        }
        else
        {
            // Weeping Goddess Mireth: luminous emerald-gold nature-sovereign arrows
            float s = 0.82f + stepIdx * 0.09f;
            Spawn("Bow_Leg_MirethShot", muzzlePos + (Vector3)(d * 0.20f), d, s, true, 1.60f);

            if (stepIdx == 2 || stepIdx == 3)
            {
                Spawn("Bow_Leg_MirethThorns", muzzlePos + (Vector3)(d * 0.95f), d, 0.85f, true, 1.65f);
            }
            if (stepIdx == 4)
            {
                Spawn("Bow_Leg_MirethThorns", muzzlePos + (Vector3)(d * 1.15f), d, 1.05f, true, 1.50f);
                Spawn("Bow_Leg_MirethBloom", muzzlePos + (Vector3)(d * 0.55f), d, 0.95f, false, 1.65f);
                SwordCombatVfx.TriggerHitStop(0.056f, 0.09f);
            }
        }
    }

    public static void PlayLegendaryMirethTargetHitVfx(Vector3 targetPos, bool isFinisher)
    {
        Vector3 p = targetPos + new Vector3(0f, 0.12f, 0f);
        if (isFinisher)
        {
            Spawn("Bow_Leg_MirethBloom", p, Vector2.right, 0.85f, false, 1.75f);
            Spawn("Bow_Leg_MirethRoot", p, Vector2.right, 0.72f, false, 1.75f);
        }
        else
        {
            Spawn("Bow_Leg_MirethBloom", p, Vector2.right, 0.52f, false, 2.0f);
        }
    }

    public static void PlayLegendaryMirethSkillQVfx(Vector3 playerPos)
    {
        Vector3 c = playerPos + new Vector3(0f, 0.15f, 0f);
        Spawn("Bow_Leg_MirethSanctuary", c, Vector2.right, 1.25f, false, 1.40f);
        Spawn("Bow_Leg_MirethBloom", c, Vector2.right, 1.10f, false, 1.45f);
        SwordCombatVfx.TriggerHitStop(0.052f, 0.10f);
    }

    public static void PlayLegendaryMirethRootTargetVfx(Vector3 targetPos)
    {
        Spawn("Bow_Leg_MirethRoot", targetPos + new Vector3(0f, 0.05f, 0f), Vector2.right, 0.88f, false, 1.35f);
    }

    public static void PlayLegendaryBloodSoakedUltVfx(Vector3 playerPos, Vector2 dir)
    {
        Vector3 c = playerPos + new Vector3(0f, 0.18f, 0f);
        Spawn("Bow_Leg_BloodExplosion", c, Vector2.right, 1.15f, false, 1.40f);
        Spawn("Bow_Leg_BloodHands", c + new Vector3(0f, -0.1f, 0f), Vector2.right, 1.10f, false, 1.45f);
        Spawn("Bow_Leg_BloodSlash", c, dir, 1.15f, true, 1.45f);
        SwordCombatVfx.TriggerHitStop(0.080f, 0.06f);
    }

    public static void PlayLegendaryBloodTargetHitVfx(Vector3 targetPos, bool isHeavyHit)
    {
        Vector3 p = targetPos + new Vector3(0f, 0.15f, 0f);
        Spawn("Bow_Leg_BloodDrain", p, Vector2.right, isHeavyHit ? 0.82f : 0.62f, false, 1.85f);
        if (isHeavyHit)
        {
            Spawn("Bow_Leg_BloodTendrils", p, Vector2.right, 0.78f, false, 1.75f);
        }
    }

    public static void PlayLegendaryBloodBathSubmergeVfx(Vector3 pos)
    {
        Spawn("Bow_Leg_BloodHands", pos + new Vector3(0f, 0.08f, 0f), Vector2.right, 1.05f, false, 1.55f);
    }

    public static void PlayLegendaryBloodBathEmergeVfx(Vector3 pos)
    {
        Vector3 c = pos + new Vector3(0f, 0.15f, 0f);
        Spawn("Bow_Leg_BloodExplosion", c, Vector2.right, 1.08f, false, 1.55f);
        Spawn("Bow_Leg_BloodTendrils", c, Vector2.right, 1.05f, false, 1.55f);
        SwordCombatVfx.TriggerHitStop(0.072f, 0.08f);
    }
}
