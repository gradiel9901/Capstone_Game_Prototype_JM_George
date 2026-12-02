using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Distinct, choreographed martial VFX system for all three swords:
/// - Basic Sword: Crisp Steel & Azure Wind (classic disciplined swordsman)
/// - Epic Sword (Dual Cutlasses): Acrobatic Twin-Blade Dark-Flame Assassin (X-crosses, flurries, phantom rings, Judgement-Cut web)
/// - Legendary Sword (Excalibur Greatsword): Weightless Radiant Sovereign (massive golden arcs, star-crests, 360 sacred halo, Excalibur sword-beam)
/// </summary>
public class SwordCombatVfx : MonoBehaviour
{
    private static SwordCombatVfx runner;
    private static Sprite cachedRazorArc;
    private static Sprite cachedThrustLance;
    private static Sprite cachedSpinRing;
    private static Sprite cachedStarFlash;
    private static Sprite cachedJudgmentLine;
    private static readonly Dictionary<string, GameObject> pixelFxCache = new Dictionary<string, GameObject>();
    private static int activeHitStopId = 0;
    private static bool isApplicationQuitting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        isApplicationQuitting = false;
        activeHitStopId = 0;
        runner = null;
        pixelFxCache.Clear();
    }

    private void OnApplicationQuit()
    {
        isApplicationQuitting = true;
        Time.timeScale = 1f;
    }

    private static SwordCombatVfx EnsureRunner()
    {
        if (isApplicationQuitting || !Application.isPlaying) return null;
        if (runner == null)
        {
            var go = new GameObject("SwordCombatVfxRunner");
            DontDestroyOnLoad(go);
            runner = go.AddComponent<SwordCombatVfx>();
        }
        return runner;
    }

    private void OnDestroy()
    {
        if (runner == this)
        {
            Time.timeScale = 1f;
            runner = null;
        }
    }

    /// <summary>
    /// Overlap-safe micro hit-stop (game-feel skill): slows Time.timeScale briefly and restores via real time.
    /// </summary>
    public static void TriggerHitStop(float duration, float slowScale = 0.08f)
    {
        if (duration <= 0.001f || isApplicationQuitting || !Application.isPlaying) return;
        var r = EnsureRunner();
        if (r != null) r.StartCoroutine(HitStopRoutine(duration, slowScale));
    }

    private static IEnumerator HitStopRoutine(float duration, float slowScale)
    {
        int myId = ++activeHitStopId;
        Time.timeScale = Mathf.Clamp(slowScale, 0.02f, 0.5f);
        yield return new WaitForSecondsRealtime(duration);
        if (myId == activeHitStopId)
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Spawns a PixelFX prefab from Assets/Resources/PixelFX/<prefabName>.prefab with crisp directional orientation.
    /// </summary>
    public static GameObject SpawnPixelFx(
        string prefabName,
        Vector3 worldPos,
        Vector2 dir,
        float scale = 1f,
        bool rotateToDir = true,
        float speedMult = 1f,
        Color? tint = null)
    {
        if (isApplicationQuitting || !Application.isPlaying) return null;
        if (!pixelFxCache.TryGetValue(prefabName, out var prefab) || prefab == null)
        {
            prefab = Resources.Load<GameObject>("PixelFX/" + prefabName);
            pixelFxCache[prefabName] = prefab;
        }
        if (prefab == null) return null;

        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Quaternion rot = rotateToDir
            ? Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)
            : Quaternion.identity;

        var inst = Instantiate(prefab, worldPos, rot);
        float sy = (rotateToDir && d.x < -0.05f) ? -scale : scale;
        inst.transform.localScale = new Vector3(scale, sy, 1f);

        if (tint.HasValue)
        {
            var sr = inst.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = tint.Value;
        }

        if (speedMult > 0.05f && Mathf.Abs(speedMult - 1f) > 0.01f)
        {
            var anim = inst.GetComponent<Animator>();
            if (anim != null) anim.speed = speedMult;
        }

        return inst;
    }

    // =========================================================================
    // PROCEDURAL CRISP PIXEL-ART VFX SPRITES
    // =========================================================================

    public static Sprite GetRazorArcSprite()
    {
        if (cachedRazorArc != null) return cachedRazorArc;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx); // 0 = right
                float a = 0f;
                if (Mathf.Abs(ang) < 1.55f)
                {
                    float taper = Mathf.Pow(Mathf.Cos(ang / 1.55f * Mathf.PI * 0.5f), 0.7f);
                    float outerEdge = 0.88f;
                    float innerEdge = outerEdge - 0.34f * taper;
                    if (r <= outerEdge && r >= innerEdge)
                    {
                        float t = (r - innerEdge) / Mathf.Max(0.001f, outerEdge - innerEdge);
                        // Bright razor outer edge tapering softly inward
                        a = Mathf.Pow(t, 1.35f) * taper;
                    }
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.45f)));
            }
        }
        tex.Apply();
        cachedRazorArc = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedRazorArc;
    }

    public static Sprite GetThrustLanceSprite()
    {
        if (cachedThrustLance != null) return cachedThrustLance;
        const int w = 64, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float halfH = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs(y - halfH) / halfH;
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)(w - 1); // 0 tail -> 1 tip
                float profile = nx < 0.72f ? (nx / 0.72f) : ((1f - nx) / 0.28f);
                float a = ny < profile * 0.85f ? (1f - ny / Mathf.Max(0.01f, profile * 0.85f)) : 0f;
                // Add bright central needle
                if (ny < 0.14f && nx > 0.15f) a = Mathf.Max(a, 1f - ny / 0.14f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.3f)));
            }
        }
        tex.Apply();
        cachedThrustLance = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.15f, 0.5f), 32f);
        return cachedThrustLance;
    }

    public static Sprite GetSpinRingSprite()
    {
        if (cachedSpinRing != null) return cachedSpinRing;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float a = 0f;
                if (r > 0.58f && r < 0.92f)
                {
                    float band = 1f - Mathf.Abs(r - 0.80f) / 0.22f;
                    float swirl = 0.55f + 0.45f * Mathf.Sin(ang * 2f + r * 6f);
                    a = band * swirl;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.4f)));
            }
        }
        tex.Apply();
        cachedSpinRing = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedSpinRing;
    }

    public static Sprite GetStarFlashSprite()
    {
        if (cachedStarFlash != null) return cachedStarFlash;
        const int size = 48;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - half) / half;
                float dy = Mathf.Abs(y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float crossH = Mathf.Clamp01(1f - dy * 7.5f) * Mathf.Clamp01(1f - dx);
                float crossV = Mathf.Clamp01(1f - dx * 7.5f) * Mathf.Clamp01(1f - dy);
                float core = Mathf.Clamp01(1f - r * 2.8f);
                float a = Mathf.Max(core, Mathf.Max(crossH, crossV));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.35f)));
            }
        }
        tex.Apply();
        cachedStarFlash = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedStarFlash;
    }

    public static Sprite GetJudgmentLineSprite()
    {
        if (cachedJudgmentLine != null) return cachedJudgmentLine;
        const int w = 64, h = 12;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float halfH = (h - 1) * 0.5f;
        float halfW = (w - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs(y - halfH) / halfH;
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs(x - halfW) / halfW;
                float a = Mathf.Clamp01(1f - ny * ny) * Mathf.Clamp01(1f - nx * nx);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.4f)));
            }
        }
        tex.Apply();
        cachedJudgmentLine = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return cachedJudgmentLine;
    }

    // =========================================================================
    // 1. BASIC SWORD — Disciplined Knight (3-Hit Steel & Azure Style)
    //    Hit 1: Crisp Steel Slash -> Hit 2: Rising Uppercut -> Hit 3: Piercing Wind-Lance Thrust
    // =========================================================================

    public static void PlayBasicSwordStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color steel = new Color(0.92f, 0.96f, 1f, 0.92f);
        Color azure = new Color(0.52f, 0.90f, 1f, 0.88f);

        switch (stepIdx)
        {
            case 0: // Hit 1: Disciplined horizontal steel slash
                if (SpawnPixelFx("Sword_Basic_Hit1_Slash", center + (Vector3)(d * 0.45f), d, 0.95f, true, 1.35f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.25f, 1f, steel, azure, 0.16f, 0f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 0.90f), steel, azure, 7, ParticleShapeKind.SharpSpark);
                break;

            case 1: // Hit 2: Rising steel uppercut
                if (SpawnPixelFx("Sword_Basic_Hit2_Uppercut", center + (Vector3)(d * 0.45f), d, 0.95f, true, 1.30f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.32f, -1f, azure, Color.white, 0.16f, 12f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 0.95f), azure, Color.white, 9, ParticleShapeKind.SharpSpark);
                break;

            default: // Hit 3 (Finisher): Piercing Wind-Lance Thrust + Steel Wind Wave
                if (SpawnPixelFx("Sword_Basic_Hit3_Thrust", center + (Vector3)(d * 0.35f), d, 1.05f, true, 1.25f) == null)
                    EnsureRunner().StartCoroutine(ThrustLanceRoutine(center, d, 1.45f, steel, azure, 0.18f));
                SpawnPixelFx("Sword_Impact_Crit", center + (Vector3)(d * 1.35f), d, 0.72f, false, 1.35f);
                TriggerHitStop(0.042f, 0.12f);
                EnsureRunner().StartCoroutine(TravellingSlashWaveRoutine(
                    center + (Vector3)(d * 0.85f), d, 4.4f, 15f, 1.15f,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.50f)), azure, Color.white));
                break;
        }
    }

    // =========================================================================
    // 2. EPIC SWORD (DUAL CUTLASSES) — Shadow Corsair Assassin (5-Hit Flurry Style)
    //    Hit 1: Twin X-Cross -> Hit 2: Cutlass Flurry -> Hit 3: Raking Claw Dash
    //    -> Hit 4: 360° Cutlass Spin -> Hit 5: Eclipse Dark-Flame Detonation
    // =========================================================================

    public static void PlayDualCutlassStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage, bool isBlackFlame)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color primary = isBlackFlame ? new Color(1f, 0.20f, 0.56f, 0.98f) : new Color(0.76f, 0.26f, 1f, 0.95f);
        Color secondary = isBlackFlame ? new Color(0.16f, 0.04f, 0.24f, 0.96f) : new Color(1f, 0.30f, 0.64f, 0.92f);
        Color core = isBlackFlame ? new Color(1f, 0.72f, 0.88f, 1f) : new Color(0.95f, 0.84f, 1f, 1f);
        float boost = isBlackFlame ? 1.18f : 1.0f;

        switch (stepIdx)
        {
            case 0: // Hit 1: Instant Twin-Blade X-Cross
                if (SpawnPixelFx("Sword_Epic_Hit1_DoubleSlash", center + (Vector3)(d * 0.50f), d, 0.95f * boost, true, 1.55f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.30f * boost, 1f, primary, core, 0.15f, 24f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.0f), primary, core, 10, ParticleShapeKind.FlameWisp);
                break;

            case 1: // Hit 2: Blistering Cutlass Flurry
                if (SpawnPixelFx("Sword_Epic_Hit2_Flurry", center + (Vector3)(d * 0.55f), d, 0.98f * boost, true, 1.60f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.35f * boost, -1f, secondary, core, 0.13f, -28f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.05f), primary, secondary, 12, ParticleShapeKind.FlameWisp);
                break;

            case 2: // Hit 3: Raking Shadow Dash-Cut + Phantom Rings
                EnsureRunner().StartCoroutine(PhantomDashRingsRoutine(center, d, primary, secondary, 3));
                if (SpawnPixelFx("Sword_Epic_Hit3_ClawDash", center + (Vector3)(d * 0.65f), d, 1.05f * boost, true, 1.45f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center + (Vector3)(d * 0.45f), d, 1.45f * boost, 1f, primary, core, 0.17f, 15f));
                break;

            case 3: // Hit 4: Acrobatic 360° Twin-Cutlass Cyclone Spin
                if (SpawnPixelFx("Sword_Epic_Hit4_SpinCut", center, d, 1.08f * boost, false, 1.45f) == null)
                    EnsureRunner().StartCoroutine(SpinRingRoutine(center, 1.6f * boost, primary, core, 0.20f, -860f));
                MagicCastVfx.SpawnImpactBurst(center, primary, secondary, 16, ParticleShapeKind.FlameWisp);
                break;

            default: // Hit 5 (Finisher): Eclipse Dark-Flame Detonation + Judgement-Cut Web
                Vector2 webCenter = (Vector2)center + d * 1.45f;
                SpawnPixelFx("Sword_Epic_Hit5_DarkExplosion", (Vector3)webCenter, d, 0.88f * boost, false, 1.55f);
                SpawnPixelFx("Sword_Epic_Hit1_DoubleSlash", (Vector3)webCenter, d, 1.15f * boost, true, 1.35f);
                TriggerHitStop(0.062f, 0.08f);
                EnsureRunner().StartCoroutine(JudgementCutWebRoutine(
                    webCenter, 1.65f * boost, Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.42f)),
                    primary, secondary, core));
                break;
        }
    }

    // =========================================================================
    // 3. LEGENDARY SWORD (EXCALIBUR GREATSWORD) — Radiant Sovereign (4-Hit Style)
    //    Hit 1: Wide Sovereign Sweep -> Hit 2: Royal Golden X-Cleave
    //    -> Hit 3: Sacred Heavy Cleave -> Hit 4: EXCALIBUR SMITE + HOLY PILLAR!
    // =========================================================================

    public static void PlayExcaliburStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage, bool isHolyArmor)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color gold = new Color(1f, 0.88f, 0.34f, 0.98f);
        Color holyWhite = new Color(1f, 0.99f, 0.88f, 1f);
        Color skyAzure = new Color(0.55f, 0.92f, 1f, 0.95f);
        float boost = isHolyArmor ? 1.18f : 1.0f;

        switch (stepIdx)
        {
            case 0: // Hit 1: Wide Sovereign Sweep
                if (SpawnPixelFx("Sword_Leg_Hit1_Sweep", center + (Vector3)(d * 0.55f), d, 1.08f * boost, true, 1.40f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.72f * boost, 1f, gold, holyWhite, 0.18f, 0f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.15f), gold, holyWhite, 12, ParticleShapeKind.SharpSpark);
                break;

            case 1: // Hit 2: Royal Golden Crossing Cleave
                if (SpawnPixelFx("Sword_Leg_Hit2_Cross", center + (Vector3)(d * 0.60f), d, 1.12f * boost, true, 1.35f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.80f * boost, -1f, holyWhite, gold, 0.18f, 14f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.25f), gold, skyAzure, 14, ParticleShapeKind.SharpSpark);
                break;

            case 2: // Hit 3: Sacred Overhead Heavy Cleave + Travelling Golden Wave
                if (SpawnPixelFx("Sword_Leg_Hit3_SacredCleave", center + (Vector3)(d * 0.65f), d, 1.10f * boost, true, 1.50f) == null)
                    EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.95f * boost, 1f, gold, holyWhite, 0.22f, 0f));
                TriggerHitStop(0.048f, 0.10f);
                EnsureRunner().StartCoroutine(TravellingSlashWaveRoutine(
                    center + (Vector3)(d * 0.90f), d, 5.4f, 20f, 1.35f * boost,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.45f)), gold, holyWhite));
                break;

            default: // Hit 4 (Finisher): EXCALIBUR — Heavenly Smite + Sacred Pillar + Sword-Beam!
                Vector3 smitePos = center + (Vector3)(d * 1.75f);
                SpawnPixelFx("Sword_Leg_Hit4_Smite", smitePos, d, 0.96f * boost, false, 1.55f);
                SpawnPixelFx("Sword_Leg_Hit4_Pillar", smitePos + (Vector3)(d * 1.4f), d, 0.85f * boost, false, 1.65f);
                TriggerHitStop(0.082f, 0.06f);
                MagicCastVfx.SpawnCastSigil(playerPos + new Vector3(0f, -0.1f, 0f), 2.2f * boost, gold, 0.38f, 6);
                MagicCastVfx.SpawnMagicBeam(
                    center + (Vector3)(d * 0.55f), d, 7.2f * boost, 1.45f * boost,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.65f)),
                    gold, holyWhite, 0.34f, ParticleShapeKind.SharpSpark);
                break;
        }
    }

    // =========================================================================
    // 4. DEDICATED PIXELFX SKILL VFX (Q & E) FOR EACH SWORD TIER
    // =========================================================================

    public static void PlaySkillQVfx(SwordSkillTheme theme, Vector3 playerPos, Vector2 dir, bool ultActive)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        float boost = ultActive ? 1.20f : 1.0f;

        if (theme == SwordSkillTheme.LegendaryHoly)
        {
            SpawnPixelFx("Sword_Leg_SkillQ_HolyLight", playerPos + new Vector3(0f, 0.1f, 0f), d, 0.95f * boost, false, 1.45f);
            if (ultActive)
            {
                SpawnPixelFx("Sword_Leg_Hit4_Smite", center + (Vector3)(d * 1.4f), d, 1.0f, false, 1.50f);
                TriggerHitStop(0.065f, 0.08f);
            }
        }
        else if (theme == SwordSkillTheme.EpicDarkFlame)
        {
            SpawnPixelFx("Sword_Epic_SkillQ_DarkReap", center + (Vector3)(d * 0.55f), d, 1.12f * boost, true, 1.55f);
            if (ultActive)
                SpawnPixelFx("Sword_Epic_Hit5_DarkExplosion", center + (Vector3)(d * 1.25f), d, 0.78f, false, 1.65f);
            TriggerHitStop(0.055f, 0.09f);
        }
        else
        {
            SpawnPixelFx("Sword_Basic_SkillQ_Cleave", center + (Vector3)(d * 0.55f), d, 1.05f, true, 1.55f);
            TriggerHitStop(0.052f, 0.10f);
        }
    }

    public static void PlaySkillEVfx(SwordSkillTheme theme, Vector3 playerPos)
    {
        Vector3 center = playerPos + new Vector3(0f, 0.15f, 0f);
        if (theme == SwordSkillTheme.LegendaryHoly)
        {
            SpawnPixelFx("Sword_Leg_SkillE_SeraphWings", center, Vector2.right, 1.05f, false, 1.35f);
            TriggerHitStop(0.055f, 0.12f);
        }
        else if (theme == SwordSkillTheme.EpicDarkFlame)
        {
            SpawnPixelFx("Sword_Epic_SkillE_BlackFlame", center, Vector2.right, 1.15f, false, 1.25f);
            SpawnPixelFx("Sword_Epic_Hit5_DarkExplosion", center, Vector2.right, 0.85f, false, 1.55f);
            TriggerHitStop(0.055f, 0.12f);
        }
        else
        {
            SpawnPixelFx("Sword_Basic_SkillE_Whirlwind", center, Vector2.right, 1.18f, false, 1.35f);
        }
    }

    public static void PlayWhirlwindPulse(Vector3 playerPos)
    {
        SpawnPixelFx("Sword_Basic_SkillE_Whirlwind", playerPos + new Vector3(0f, 0.15f, 0f), Vector2.right, 1.15f, false, 1.45f);
    }

    // =========================================================================
    // COROUTINE VFX BUILDING BLOCKS
    // =========================================================================

    private static IEnumerator DelayedSweepArcRoutine(Vector3 origin, Vector2 dir, float scale, float swingSign, Color primary, Color core, float dur, float extraTilt, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        yield return SweepArcRoutine(origin, dir, scale, swingSign, primary, core, dur, extraTilt);
    }

    private static IEnumerator SweepArcRoutine(Vector3 origin, Vector2 dir, float scale, float swingSign, Color primary, Color core, float dur, float extraTilt)
    {
        float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + extraTilt;
        var go = new GameObject("SwordRazorArcVFX");
        go.transform.position = origin + (Vector3)(dir * 0.58f);
        go.transform.localScale = new Vector3(scale, scale * swingSign, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRazorArcSprite();
        sr.sortingOrder = 21;
        sr.color = core;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p) * (1f - p);
            go.transform.rotation = Quaternion.Euler(0f, 0f, baseAng + Mathf.Lerp(-48f, 52f, ease) * swingSign);
            go.transform.position = origin + (Vector3)(dir * Mathf.Lerp(0.45f, 1.08f, ease));
            go.transform.localScale = new Vector3(scale * Mathf.Lerp(0.85f, 1.18f, ease), scale * swingSign * Mathf.Lerp(0.85f, 1.12f, ease), 1f);
            Color c = Color.Lerp(core, primary, p * 0.85f);
            sr.color = new Color(c.r, c.g, c.b, c.a * (1f - p * p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator ThrustLanceRoutine(Vector3 origin, Vector2 dir, float scale, Color primary, Color core, float dur)
    {
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        var go = new GameObject("SwordThrustLanceVFX");
        go.transform.position = origin + (Vector3)(dir * 0.35f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetThrustLanceSprite();
        sr.sortingOrder = 21;
        sr.color = core;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            go.transform.position = origin + (Vector3)(dir * Mathf.Lerp(0.35f, 1.45f, ease));
            go.transform.localScale = new Vector3(scale * Mathf.Lerp(0.6f, 1.55f, ease), scale * Mathf.Lerp(1.1f, 0.35f, p), 1f);
            Color c = Color.Lerp(core, primary, p);
            sr.color = new Color(c.r, c.g, c.b, 1f - p * p);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator SpinRingRoutine(Vector3 origin, float scale, Color primary, Color core, float dur, float rotSpeed)
    {
        var go = new GameObject("SwordSpinRingVFX");
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * (scale * 0.55f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSpinRingSprite();
        sr.sortingOrder = 20;
        sr.color = core;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            if (PlayerController.Instance != null)
                go.transform.position = PlayerController.Instance.transform.position + new Vector3(0f, 0.25f, 0f);
            go.transform.localScale = Vector3.one * Mathf.Lerp(scale * 0.65f, scale * 1.25f, ease);
            go.transform.Rotate(0f, 0f, rotSpeed * Time.deltaTime);
            Color c = Color.Lerp(core, primary, p);
            sr.color = new Color(c.r, c.g, c.b, 1f - p * p);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator StarFlashRoutine(Vector3 pos, float scale, Color col, float dur)
    {
        var go = new GameObject("SwordStarFlashVFX");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetStarFlashSprite();
        sr.sortingOrder = 22;
        sr.color = col;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float pop = p < 0.25f ? Mathf.Lerp(0.3f, 1.25f, p / 0.25f) : Mathf.Lerp(1.25f, 0.15f, (p - 0.25f) / 0.75f);
            go.transform.localScale = Vector3.one * (scale * pop);
            go.transform.Rotate(0f, 0f, 95f * Time.deltaTime);
            sr.color = new Color(col.r, col.g, col.b, 1f - p * p);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator PhantomDashRingsRoutine(Vector3 origin, Vector2 dir, Color primary, Color secondary, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 p = origin + (Vector3)(dir * (i * 0.55f));
            MagicCastVfx.SpawnImpactRing(p, 0.85f + i * 0.18f, i % 2 == 0 ? primary : secondary, 0.20f);
            yield return new WaitForSeconds(0.035f);
        }
    }

    private static IEnumerator JudgementCutWebRoutine(Vector2 center, float radius, int bonusAoeDmg, Color primary, Color secondary, Color core)
    {
        float[] angles = { 18f, -32f, 68f, -72f, 4f };
        for (int i = 0; i < angles.Length; i++)
        {
            Vector2 offset = Random.insideUnitCircle * (radius * 0.28f);
            var lineGo = new GameObject("JudgementCutSlashLine");
            lineGo.transform.position = center + offset;
            lineGo.transform.rotation = Quaternion.Euler(0f, 0f, angles[i]);
            lineGo.transform.localScale = new Vector3(radius * 1.45f, 0.34f, 1f);
            var sr = lineGo.AddComponent<SpriteRenderer>();
            sr.sprite = GetJudgmentLineSprite();
            sr.sortingOrder = 22;
            sr.color = i == 4 ? core : (i % 2 == 0 ? primary : secondary);
            EnsureRunner().StartCoroutine(FadeLineRoutine(lineGo, sr, 0.20f));
            yield return new WaitForSeconds(0.032f);
        }

        // Delayed burst detonation at the end of the 5-slash web!
        MagicCastVfx.SpawnImpactRing(center, radius * 1.25f, primary, 0.26f);
        MagicCastVfx.SpawnImpactBurst(center, primary, secondary, 24, ParticleShapeKind.FlameWisp);
        EnsureRunner().StartCoroutine(StarFlashRoutine(center, radius * 0.95f, core, 0.24f));

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                enemy.TakeDamage(bonusAoeDmg);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(bonusAoeDmg);
            }
        }
    }

    private static IEnumerator FadeLineRoutine(GameObject go, SpriteRenderer sr, float dur)
    {
        float t = 0f;
        Vector3 initScale = go.transform.localScale;
        Color initCol = sr.color;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            go.transform.localScale = new Vector3(initScale.x * (1f + p * 0.22f), initScale.y * (1f - p * 0.75f), 1f);
            sr.color = new Color(initCol.r, initCol.g, initCol.b, initCol.a * (1f - p * p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator TravellingSlashWaveRoutine(
        Vector3 startPos, Vector2 dir, float range, float speed, float scale, int dmg, Color primary, Color core)
    {
        var go = new GameObject("TravellingSwordWaveVFX");
        go.transform.position = startPos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRazorArcSprite();
        sr.sortingOrder = 21;
        sr.color = core;

        float traveled = 0f;
        var damaged = new HashSet<GameObject>();
        while (traveled < range && go != null)
        {
            float step = speed * Time.deltaTime;
            traveled += step;
            go.transform.position += (Vector3)(dir * step);
            float p = Mathf.Clamp01(traveled / range);
            go.transform.localScale = Vector3.one * (scale * Mathf.Lerp(0.95f, 1.35f, p));
            Color c = Color.Lerp(core, primary, p * 0.7f);
            sr.color = new Color(c.r, c.g, c.b, 1f - p * p);

            Collider2D[] hits = Physics2D.OverlapCircleAll(go.transform.position, 0.85f * scale);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null || col.isTrigger || damaged.Contains(col.gameObject)) continue;
                var enemy = col.GetComponent<EnemyHealth>();
                if (enemy != null)
                {
                    damaged.Add(col.gameObject);
                    enemy.TakeDamage(dmg);
                    MagicCastVfx.SpawnImpactBurst(col.transform.position, primary, core, 8, ParticleShapeKind.SharpSpark);
                    continue;
                }
                var dummy = col.GetComponent<DummyTarget>();
                if (dummy != null)
                {
                    damaged.Add(col.gameObject);
                    dummy.TakeDamage(dmg);
                }
            }
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator ExcaliburLightPillarsRoutine(Vector3 origin, Vector2 dir, Color gold, Color core, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pPos = origin + (Vector3)(dir * (1.8f + i * 1.75f));
            var pillar = new GameObject("ExcaliburLightPillar");
            pillar.transform.position = pPos + new Vector3(0f, 1.25f, 0f);
            pillar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            pillar.transform.localScale = new Vector3(2.8f, 0.72f, 1f);
            var sr = pillar.AddComponent<SpriteRenderer>();
            sr.sprite = MagicCastVfx.GetProceduralBeamSprite();
            sr.sortingOrder = 21;
            sr.color = core;
            EnsureRunner().StartCoroutine(FadeLineRoutine(pillar, sr, 0.28f));
            MagicCastVfx.SpawnImpactRing(pPos, 1.25f, gold, 0.24f);
            yield return new WaitForSeconds(0.045f);
        }
    }
}
