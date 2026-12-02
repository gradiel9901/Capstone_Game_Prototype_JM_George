using UnityEngine;

/// <summary>
/// Tiered PixelFX VFX controller for all three Staffs:
/// - Basic Staff: Arcane Mage (clean cyan-indigo mana burst, rune circle, blink-in/out rift portals)
/// - Epic Staff: Cosmic / Astral Sovereign (star charge, starfall streaks, black-hole singularity, cosmic beam,
///   shooting stars, and cataclysmic Extinction molten-cosmic blast)
/// - Legendary Staff: Shadow Monarch / Solo-Leveling Necromancer (massive scythe-reap crescents, soul drain,
///   erupting shadow tendrils & grasping hands, orbiting necro-skulls, hex sigil, black eclipse corona,
///   abyssal lightning strike, Skeleton Armor shadow flames, and the iconic ARISE! magic circle & shadow eruption)
/// </summary>
public static class StaffCombatVfx
{
    private static GameObject Spawn(string prefabName, Vector3 pos, Vector2 dir, float scale, bool rotateToDir, float speedMult = 1f, float maxLifetime = 0f)
    {
        var go = SwordCombatVfx.SpawnPixelFx(prefabName, pos, dir, scale, rotateToDir, speedMult);
        if (go != null && maxLifetime > 0.05f)
        {
            Object.Destroy(go, maxLifetime);
        }
        return go;
    }

    // =========================================================================
    // 1. BASIC STAFF — Arcane Mage
    // =========================================================================

    public static void PlayBasicCastStep(int stepIdx, Vector3 tipPos, Vector2 targetPos, Vector2 dir)
    {
        if (stepIdx == 2)
        {
            Spawn("Staff_Basic_ArcaneBurst", tipPos + (Vector3)(dir.normalized * 0.25f), dir, 0.78f, false, 1.65f);
        }
        else if (stepIdx == 3)
        {
            Spawn("Staff_Basic_RuneCircle", targetPos, dir, 0.95f, false, 1.40f, 1.25f);
        }
        else if (stepIdx >= 4)
        {
            Spawn("Staff_Basic_MagicCast", tipPos, dir, 0.85f, false, 1.85f);
            SwordCombatVfx.TriggerHitStop(0.040f, 0.12f);
        }
    }

    public static void PlayBasicRiftShift(Vector2 origin, Vector2 dest)
    {
        Spawn("Staff_Basic_BlinkOut", origin + new Vector2(0f, 0.3f), Vector2.right, 1.0f, false, 1.65f);
        Spawn("Staff_Basic_BlinkIn",  dest   + new Vector2(0f, 0.3f), Vector2.right, 1.0f, false, 1.65f);
    }

    // =========================================================================
    // 2. EPIC STAFF — Cosmic / Astral Sovereign
    // =========================================================================

    public static void PlayEpicCosmicStep(int stepIdx, Vector3 tipPos, Vector3 playerPos, Vector2 targetPos, Vector2 dir)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        switch (stepIdx)
        {
            case 0: // Hit 1: Sweeping Astral Comet
                Spawn("Staff_Epic_StarCharge", tipPos, d, 0.82f, false, 1.75f, 0.65f);
                break;

            case 1: // Hit 2: Orbital Twin Stars
                Spawn("Staff_Epic_StarBurst", playerPos + new Vector3(0f, 0.25f, 0f), d, 0.92f, false, 1.65f);
                break;

            case 2: // Hit 3: Sky-Drop Starfall Lance
                Spawn("Staff_Epic_StarFall", targetPos, d, 0.95f, false, 1.60f);
                SwordCombatVfx.TriggerHitStop(0.036f, 0.14f);
                break;

            case 3: // Hit 4: Nebula Singularity (Black Hole + Implosion)
                Spawn("Staff_Epic_Implosion", tipPos + (Vector3)(d * 0.45f), d, 0.88f, false, 1.60f);
                Spawn("Staff_Epic_BlackHole", targetPos, d, 0.95f, false, 1.25f, 1.45f);
                SwordCombatVfx.TriggerHitStop(0.045f, 0.12f);
                break;

            default: // Hit 5 (Finisher): Supernova Constellation (Starfall + Cosmic Beam + Plasma Supernova!)
                Spawn("Staff_Epic_StarFall", targetPos, d, 1.15f, false, 1.50f);
                Spawn("Staff_Epic_PlasmaSupernova", targetPos, d, 1.05f, false, 1.45f);
                Spawn("Staff_Epic_CosmicBeam", tipPos + (Vector3)(d * 1.4f), d, 1.08f, true, 1.35f, 0.72f);
                SwordCombatVfx.TriggerHitStop(0.068f, 0.08f);
                break;
        }
    }

    public static void PlayEpicShootingStarZone(Vector2 center)
    {
        Spawn("Staff_Epic_StarFall", center, Vector2.right, 1.25f, false, 1.25f);
        Spawn("Staff_Epic_BlackHole", center, Vector2.right, 1.05f, false, 1.15f, 2.8f);
    }

    public static void PlayEpicShootingStarImpact(Vector2 impactPos)
    {
        Spawn("Staff_Epic_PlasmaSupernova", impactPos, Vector2.right, 0.65f, false, 1.85f);
    }

    public static void PlayEpicExtinctionWarning(Vector2 center)
    {
        Spawn("Staff_Epic_BlackHole", center, Vector2.right, 1.45f, false, 1.30f, 0.85f);
        Spawn("Staff_Epic_Implosion", center, Vector2.right, 1.35f, false, 1.45f);
    }

    public static void PlayEpicExtinctionImpact(Vector2 center)
    {
        Spawn("Staff_Epic_ExtinctionBlast", center, Vector2.right, 1.45f, false, 1.35f);
        Spawn("Staff_Epic_PlasmaSupernova", center, Vector2.right, 1.35f, false, 1.30f);
        Spawn("Staff_Epic_StarFall", center, Vector2.right, 1.30f, false, 1.40f);
        SwordCombatVfx.TriggerHitStop(0.095f, 0.05f);
    }

    // =========================================================================
    // 3. LEGENDARY STAFF — Shadow Monarch / Solo-Leveling Necromancer
    // =========================================================================

    public static void PlayLegendaryNecroStep(int stepIdx, Vector3 tipPos, Vector3 playerPos, Vector2 targetPos, Vector2 dir)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 pCenter = playerPos + new Vector3(0f, 0.25f, 0f);

        switch (stepIdx)
        {
            case 0: // Hit 1: Monarch Scythe Reap + Shadow Flame Wake
                Spawn("Staff_Leg_ScytheReap", pCenter + (Vector3)(d * 0.55f), d, 1.08f, true, 1.75f);
                Spawn("Staff_Leg_ShadowFlames", tipPos, d, 0.65f, false, 1.50f, 0.65f);
                break;

            case 1: // Hit 2: Reverse Scythe Reap + Soul-Drain Rip
                var rev = Spawn("Staff_Leg_ScytheReap", pCenter + (Vector3)(d * 0.60f), d, 1.15f, true, 1.75f);
                if (rev != null)
                {
                    var s = rev.transform.localScale;
                    rev.transform.localScale = new Vector3(s.x, -s.y, s.z);
                }
                Spawn("Staff_Leg_SoulDrain", pCenter + (Vector3)(d * 0.95f), d, 0.92f, true, 1.45f, 0.85f);
                break;

            case 2: // Hit 3: Shadow Spike Fissure — Grasping Hands & Tendrils tearing out along the line!
                Spawn("Staff_Leg_GraspingHands", pCenter + (Vector3)(d * 1.9f), d, 0.92f, false, 1.65f);
                Spawn("Staff_Leg_ShadowTendrils", pCenter + (Vector3)(d * 3.8f), d, 1.02f, false, 1.55f);
                Spawn("Staff_Leg_DarkExplosion", pCenter + (Vector3)(d * 5.2f), d, 0.68f, false, 1.80f);
                SwordCombatVfx.TriggerHitStop(0.048f, 0.10f);
                break;

            case 3: // Hit 4: Soul Siphon Sigil — Hex Sigil + Orbiting Necro-Skulls + Soul Drain!
                Spawn("Staff_Leg_HexSigil", targetPos, d, 1.15f, false, 1.55f);
                Spawn("Staff_Leg_NecroSkulls", targetPos + new Vector2(0f, 0.2f), d, 1.05f, false, 1.35f, 1.35f);
                Spawn("Staff_Leg_SoulDrain", targetPos, -d, 0.95f, true, 1.40f, 0.95f);
                SwordCombatVfx.TriggerHitStop(0.056f, 0.09f);
                break;

            default: // Hit 5 (Finisher): MONARCH'S ABYSSAL JUDGMENT!
                Spawn("Staff_Leg_ScytheReap", pCenter + (Vector3)(d * 0.65f), d, 1.32f, true, 1.55f);
                Spawn("Staff_Leg_Eclipse", targetPos + new Vector2(0f, 0.35f), d, 1.25f, false, 1.35f, 1.45f);
                Spawn("Staff_Leg_DarkExplosion", targetPos, d, 1.18f, false, 1.45f);
                Spawn("Staff_Leg_AbyssStrike", targetPos, d, 1.12f, false, 1.55f);
                Spawn("Staff_Leg_GraspingHands", targetPos + new Vector2(0f, -0.25f), d, 1.15f, false, 1.55f);
                SwordCombatVfx.TriggerHitStop(0.090f, 0.05f);
                break;
        }
    }

    public static void PlayLegendarySkeletonArmorActivate(Vector3 playerPos)
    {
        Vector3 c = playerPos + new Vector3(0f, 0.25f, 0f);
        Spawn("Staff_Leg_NecroSkulls", c, Vector2.right, 1.18f, false, 1.25f, 1.65f);
        Spawn("Staff_Leg_ShadowFlames", c, Vector2.right, 1.25f, false, 1.35f, 1.35f);
        Spawn("Staff_Leg_HexSigil", c, Vector2.right, 1.15f, false, 1.55f);
        SwordCombatVfx.TriggerHitStop(0.055f, 0.10f);
    }

    public static void PlayLegendaryAriseUltimate(Vector2 originPos)
    {
        Vector3 c = new Vector3(originPos.x, originPos.y, 0f);
        // The iconic Solo-Leveling "ARISE!" Monarch eruption
        Spawn("Staff_Leg_AriseCast", c, Vector2.right, 1.45f, false, 1.35f);
        Spawn("Staff_Leg_Eclipse", c + new Vector3(0f, 0.45f, 0f), Vector2.right, 1.40f, false, 1.25f, 2.2f);
        Spawn("Staff_Leg_DarkExplosion", c, Vector2.right, 1.30f, false, 1.35f);
        Spawn("Staff_Leg_GraspingHands", c + new Vector3(-1.35f, -0.2f, 0f), Vector2.right, 1.15f, false, 1.40f);
        Spawn("Staff_Leg_ShadowTendrils", c + new Vector3(1.35f, -0.2f, 0f), Vector2.right, 1.15f, false, 1.40f);
        Spawn("Staff_Leg_NecroSkulls", c + new Vector3(0f, 0.3f, 0f), Vector2.right, 1.30f, false, 1.20f, 2.4f);
        SwordCombatVfx.TriggerHitStop(0.095f, 0.05f);
    }
}
