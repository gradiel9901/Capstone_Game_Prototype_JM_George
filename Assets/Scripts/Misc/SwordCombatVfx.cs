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

    private static SwordCombatVfx EnsureRunner()
    {
        if (runner == null)
        {
            var go = new GameObject("SwordCombatVfxRunner");
            DontDestroyOnLoad(go);
            runner = go.AddComponent<SwordCombatVfx>();
        }
        return runner;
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
    // 1. BASIC SWORD — Disciplined Steel & Azure Wind
    // =========================================================================

    public static void PlayBasicSwordStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color steel = new Color(0.92f, 0.96f, 1f, 0.92f);
        Color azure = new Color(0.52f, 0.90f, 1f, 0.88f);

        switch (stepIdx)
        {
            case 0: // Clean horizontal steel cleave
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.25f, 1f, steel, azure, 0.16f, 0f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 0.95f), steel, azure, 8, ParticleShapeKind.SharpSpark);
                break;

            case 1: // Reverse rising steel cut
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.32f, -1f, azure, Color.white, 0.16f, 12f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.0f), azure, Color.white, 10, ParticleShapeKind.SharpSpark);
                break;

            case 2: // Piercing wind-lance thrust
                EnsureRunner().StartCoroutine(ThrustLanceRoutine(center, d, 1.45f, steel, azure, 0.18f));
                MagicCastVfx.SpawnImpactRing(center - (Vector3)(d * 0.25f), 0.95f, azure, 0.18f);
                break;

            case 3: // 360-degree steel cyclone spin cut
                EnsureRunner().StartCoroutine(SpinRingRoutine(center, 1.55f, steel, azure, 0.22f, -720f));
                MagicCastVfx.SpawnImpactBurst(center, steel, azure, 14, ParticleShapeKind.SharpSpark);
                break;

            default: // Sky-splitting overhead cleave + short Steel Wind Wave
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.65f, 1f, Color.white, azure, 0.22f, 0f));
                EnsureRunner().StartCoroutine(StarFlashRoutine(center + (Vector3)(d * 1.15f), 1.1f, Color.white, 0.20f));
                EnsureRunner().StartCoroutine(TravellingSlashWaveRoutine(
                    center + (Vector3)(d * 0.85f), d, 4.2f, 15f, 1.25f,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.55f)), azure, Color.white));
                break;
        }
    }

    // =========================================================================
    // 2. EPIC SWORD (DUAL CUTLASSES) — Acrobatic Twin-Blade Dark-Flame Assassin
    // =========================================================================

    public static void PlayDualCutlassStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage, bool isBlackFlame)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color primary = isBlackFlame ? new Color(1f, 0.20f, 0.56f, 0.98f) : new Color(0.76f, 0.26f, 1f, 0.95f);
        Color secondary = isBlackFlame ? new Color(0.16f, 0.04f, 0.24f, 0.96f) : new Color(1f, 0.30f, 0.64f, 0.92f);
        Color core = isBlackFlame ? new Color(1f, 0.72f, 0.88f, 1f) : new Color(0.95f, 0.84f, 1f, 1f);
        float boost = isBlackFlame ? 1.22f : 1.0f;

        switch (stepIdx)
        {
            case 0: // Hit 1: Twin-Snap X-Cross Slash (2 rapid crossing cutlass arcs + intersection glint)
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.30f * boost, 1f, primary, core, 0.15f, 24f));
                EnsureRunner().StartCoroutine(DelayedSweepArcRoutine(center, d, 1.30f * boost, -1f, secondary, primary, 0.15f, -24f, 0.045f));
                EnsureRunner().StartCoroutine(StarFlashRoutine(center + (Vector3)(d * 1.05f), 0.95f * boost, core, 0.18f));
                break;

            case 1: // Hit 2: Triple Cutlass Flurry (3 staggered ultra-fast diagonal ribbons)
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.25f * boost, 1f, primary, core, 0.13f, 28f));
                EnsureRunner().StartCoroutine(DelayedSweepArcRoutine(center, d, 1.35f * boost, -1f, secondary, core, 0.13f, -28f, 0.04f));
                EnsureRunner().StartCoroutine(DelayedSweepArcRoutine(center, d, 1.42f * boost, 1f, core, primary, 0.15f, 0f, 0.08f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.05f), primary, secondary, 14, ParticleShapeKind.FlameWisp);
                break;

            case 2: // Hit 3: Phantom Corkscrew Dash (3 afterimage rings + twin spiral arcs)
                EnsureRunner().StartCoroutine(PhantomDashRingsRoutine(center, d, primary, secondary, 3));
                EnsureRunner().StartCoroutine(SweepArcRoutine(center + (Vector3)(d * 0.45f), d, 1.45f * boost, 1f, primary, core, 0.17f, 15f));
                EnsureRunner().StartCoroutine(DelayedSweepArcRoutine(center + (Vector3)(d * 0.75f), d, 1.45f * boost, -1f, secondary, core, 0.17f, -15f, 0.05f));
                break;

            case 3: // Hit 4: Crimson Scissor-Rip (wide converging pincer-X + dark star-burst)
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.62f * boost, 1f, primary, core, 0.19f, 38f));
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.62f * boost, -1f, secondary, core, 0.19f, -38f));
                EnsureRunner().StartCoroutine(StarFlashRoutine(center + (Vector3)(d * 1.2f), 1.35f * boost, primary, 0.24f));
                MagicCastVfx.SpawnImpactRing(center + (Vector3)(d * 1.2f), 1.45f * boost, primary, 0.22f);
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.2f), primary, secondary, 18, ParticleShapeKind.FlameWisp);
                break;

            default: // Hit 5: Eclipse Thousand-Cuts (5-slash Judgement-Cut web + Dark-Flame shockwave)
                Vector2 webCenter = (Vector2)center + d * 1.65f;
                EnsureRunner().StartCoroutine(JudgementCutWebRoutine(
                    webCenter, 1.85f * boost, Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.45f)),
                    primary, secondary, core));
                break;
        }
    }

    // =========================================================================
    // 3. LEGENDARY SWORD (EXCALIBUR GREATSWORD) — Weightless Radiant Sovereign
    // =========================================================================

    public static void PlayExcaliburStep(int stepIdx, Vector3 playerPos, Vector2 dir, int stepDamage, bool isHolyArmor)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 center = playerPos + new Vector3(0f, 0.25f, 0f);
        Color gold = new Color(1f, 0.88f, 0.34f, 0.98f);
        Color holyWhite = new Color(1f, 0.99f, 0.88f, 1f);
        Color skyAzure = new Color(0.55f, 0.92f, 1f, 0.95f);
        float boost = isHolyArmor ? 1.22f : 1.0f;

        switch (stepIdx)
        {
            case 0: // Hit 1: Weightless Sovereign Sweep (massive, effortless golden crescent)
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.72f * boost, 1f, gold, holyWhite, 0.18f, 0f));
                EnsureRunner().StartCoroutine(DelayedSweepArcRoutine(center, d, 1.50f * boost, 1f, skyAzure, holyWhite, 0.16f, 0f, 0.03f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.2f), gold, holyWhite, 12, ParticleShapeKind.SharpSpark);
                break;

            case 1: // Hit 2: Radiant Rising Arc + Celestial 4-Point Star-Crest
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 1.80f * boost, -1f, holyWhite, gold, 0.18f, 14f));
                EnsureRunner().StartCoroutine(StarFlashRoutine(center + (Vector3)(d * 1.35f) + new Vector3(0f, 0.28f, 0f), 1.45f * boost, holyWhite, 0.24f));
                MagicCastVfx.SpawnImpactBurst(center + (Vector3)(d * 1.25f), gold, skyAzure, 14, ParticleShapeKind.SharpSpark);
                break;

            case 2: // Hit 3: Excalibur Flash-Step Sword-Light Lance
                EnsureRunner().StartCoroutine(ThrustLanceRoutine(center, d, 2.05f * boost, gold, holyWhite, 0.20f));
                MagicCastVfx.SpawnCastSigil(center + (Vector3)(d * 0.2f), 1.15f * boost, gold, 0.24f, 17);
                EnsureRunner().StartCoroutine(TravellingSlashWaveRoutine(
                    center + (Vector3)(d * 0.9f), d, 5.2f, 20f, 1.35f * boost,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.45f)), gold, holyWhite));
                break;

            case 3: // Hit 4: Ring of the Chosen (360° Weightless Golden Halo + Sacred Ground Circle)
                EnsureRunner().StartCoroutine(SpinRingRoutine(center, 2.05f * boost, gold, holyWhite, 0.24f, -960f));
                MagicCastVfx.SpawnCastSigil(playerPos + new Vector3(0f, -0.1f, 0f), 2.15f * boost, skyAzure, 0.34f, 6);
                MagicCastVfx.SpawnImpactBurst(center, gold, skyAzure, 20, ParticleShapeKind.SharpSpark);
                break;

            default: // Hit 5: EXCALIBUR — Promised Victory Sword-Beam Wave!
                EnsureRunner().StartCoroutine(SweepArcRoutine(center, d, 2.25f * boost, 1f, holyWhite, gold, 0.24f, 0f));
                EnsureRunner().StartCoroutine(StarFlashRoutine(center + (Vector3)(d * 0.9f), 1.95f * boost, holyWhite, 0.28f));
                MagicCastVfx.SpawnCastSigil(playerPos + new Vector3(0f, -0.1f, 0f), 2.4f * boost, gold, 0.42f, 6);
                MagicCastVfx.SpawnMagicBeam(
                    center + (Vector3)(d * 0.55f), d, 7.5f * boost, 1.55f * boost,
                    Mathf.Max(1, Mathf.RoundToInt(stepDamage * 0.65f)),
                    gold, holyWhite, 0.36f, ParticleShapeKind.SharpSpark);
                // 3 heavenly light pillars erupting along the Excalibur beam path
                EnsureRunner().StartCoroutine(ExcaliburLightPillarsRoutine(center, d, gold, holyWhite, 3));
                break;
        }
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
