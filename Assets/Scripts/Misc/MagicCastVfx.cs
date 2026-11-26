using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural + sprite-based magic VFX helper for all three Staves:
/// - Rotating Arcane / Cosmic / Necrotic magic rune circles
/// - Instant crackling magical beams (core + outer aura + rune rings)
/// - Targeted ground rune detonations (telegraph -> AoE eruption)
/// - Diagonal sky-drop Starfall Lances
/// - Sequential erupting Shadow Spike Fissures
/// - Crescent Shadow Scythe Slash Waves
/// </summary>
public class MagicCastVfx : MonoBehaviour
{
    private static MagicCastVfx runner;
    private static Sprite cachedRuneRingSprite;
    private static Sprite cachedOrbSprite;
    private static Sprite cachedBeamSprite;
    private static Sprite cachedSlashArcSprite;
    private static readonly ParticleSystem[] SharedSystems = new ParticleSystem[3];

    private static MagicCastVfx EnsureRunner()
    {
        if (runner == null)
        {
            var go = new GameObject("MagicCastVfxRunner");
            DontDestroyOnLoad(go);
            runner = go.AddComponent<MagicCastVfx>();
        }
        return runner;
    }

    public static ParticleSystem GetSharedParticleSystem(ParticleShapeKind kind)
    {
        int idx = (int)kind;
        if (SharedSystems[idx] == null)
        {
            SharedSystems[idx] = ParticleVfxFactory.CreateConfiguredParticleSystem(
                $"MagicCastVfxPS_{kind}",
                EnsureRunner().transform,
                kind,
                20
            );
        }
        return SharedSystems[idx];
    }

    public static Sprite GetProceduralRuneRingSprite()
    {
        if (cachedRuneRingSprite != null) return cachedRuneRingSprite;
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

                float alpha = 0f;
                // Outer crisp rune ring
                if (Mathf.Abs(r - 0.86f) < 0.065f) alpha = Mathf.Max(alpha, 1f);
                // Inner ring
                if (Mathf.Abs(r - 0.60f) < 0.045f) alpha = Mathf.Max(alpha, 0.85f);
                // 6-point star / geometric sigil spokes
                float star = Mathf.Abs(Mathf.Cos(ang * 3f));
                if (r > 0.25f && r < 0.84f && Mathf.Abs(r - (0.48f + 0.32f * star)) < 0.048f)
                    alpha = Mathf.Max(alpha, 0.92f);
                // Rune notches between outer & inner rings
                if (r > 0.64f && r < 0.82f && Mathf.Sin(ang * 12f) > 0.65f)
                    alpha = Mathf.Max(alpha, 0.85f);
                // Soft inner core glow
                if (r < 0.24f) alpha = Mathf.Max(alpha, (1f - r / 0.24f) * 0.7f);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
            }
        }
        tex.Apply();
        cachedRuneRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedRuneRingSprite;
    }

    public static Sprite GetProceduralOrbSprite()
    {
        if (cachedOrbSprite != null) return cachedOrbSprite;
        const int size = 32;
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
                float a = Mathf.Clamp01(1f - r);
                a = a * a;
                // Bright white center core
                float core = Mathf.Clamp01(1f - r * 2.2f);
                float lum = Mathf.Lerp(0.8f, 1f, core);
                tex.SetPixel(x, y, new Color(lum, lum, lum, Mathf.Clamp01(a * 1.4f)));
            }
        }
        tex.Apply();
        cachedOrbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedOrbSprite;
    }

    public static Sprite GetProceduralBeamSprite()
    {
        if (cachedBeamSprite != null) return cachedBeamSprite;
        const int w = 32;
        const int h = 16;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float halfH = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs(y - halfH) / halfH;
            float a = Mathf.Clamp01(1f - ny * ny);
            for (int x = 0; x < w; x++)
            {
                float tipFade = x < 2 ? (x + 1) / 3f : (x > w - 3 ? (w - x) / 3f : 1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * tipFade));
            }
        }
        tex.Apply();
        cachedBeamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 32f);
        return cachedBeamSprite;
    }

    public static Sprite GetProceduralSlashArcSprite()
    {
        if (cachedSlashArcSprite != null) return cachedSlashArcSprite;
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
                float ang = Mathf.Atan2(dy, dx); // -PI..PI, right is 0
                float a = 0f;
                if (Mathf.Abs(ang) < 1.35f)
                {
                    float taper = Mathf.Cos(ang / 1.35f * Mathf.PI * 0.5f);
                    float thickness = 0.24f * taper;
                    float distFromArc = Mathf.Abs(r - 0.72f);
                    if (distFromArc < thickness)
                    {
                        a = (1f - distFromArc / thickness) * taper;
                    }
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.4f)));
            }
        }
        tex.Apply();
        cachedSlashArcSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedSlashArcSprite;
    }

    public static void SpawnCastSigil(Vector3 position, float scale, Color color, float duration = 0.28f, int sortingOrder = 17, Sprite customSprite = null)
    {
        EnsureRunner().StartCoroutine(CastSigilRoutine(position, scale, color, duration, sortingOrder, customSprite));
    }

    public static void SpawnImpactRing(Vector3 position, float endRadius, Color color, float duration = 0.22f, Sprite customSprite = null)
    {
        EnsureRunner().StartCoroutine(ImpactRingRoutine(position, endRadius, color, duration, customSprite));
    }

    public static void SpawnImpactBurst(Vector3 position, Color primary, Color secondary, int count = 14, ParticleShapeKind shape = ParticleShapeKind.SharpSpark)
    {
        var ps = GetSharedParticleSystem(shape);
        if (ps == null) return;
        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float spd = Random.Range(2.0f, 5.4f);
            ep.position = position + (Vector3)(d * 0.14f);
            ep.velocity = new Vector3(d.x * spd, d.y * spd, 0f);
            ep.startSize = Random.Range(0.18f, 0.38f);
            ep.startLifetime = Random.Range(0.18f, 0.38f);
            ep.startColor = (i % 2 == 0) ? primary : secondary;
            ps.Emit(ep, 1);
        }
    }

    /// <summary>
    /// Fires an instant piercing magical beam with a glowing inner white core, colored outer beam,
    /// cast rune circle at the origin, and crackling energy rings along the beam path.
    /// </summary>
    public static void SpawnMagicBeam(
        Vector3 origin,
        Vector2 direction,
        float length,
        float width,
        int damage,
        Color outerColor,
        Color coreColor,
        float duration = 0.28f,
        ParticleShapeKind sparkShape = ParticleShapeKind.SharpSpark)
    {
        EnsureRunner().StartCoroutine(MagicBeamRoutine(origin, direction, length, width, damage, outerColor, coreColor, duration, sparkShape));
    }

    /// <summary>
    /// Summons a spinning ground rune under a target position that charges briefly then erupts in an AoE shockwave.
    /// </summary>
    public static void SpawnGroundRuneDetonation(
        Vector2 center,
        float radius,
        float telegraphDuration,
        int damage,
        Color outerColor,
        Color coreColor,
        Sprite customRuneSprite = null,
        bool pullEnemiesSlightly = false,
        float energyBonusOnHit = 0f,
        ParticleShapeKind sparkShape = ParticleShapeKind.SharpSpark)
    {
        EnsureRunner().StartCoroutine(GroundRuneDetonationRoutine(
            center, radius, telegraphDuration, damage, outerColor, coreColor,
            customRuneSprite, pullEnemiesSlightly, energyBonusOnHit, sparkShape));
    }

    /// <summary>
    /// Calls down a diagonal shooting star from the sky onto the target with a ground star-sigil telegraph.
    /// </summary>
    public static void SpawnSkyStarfall(
        Vector2 impactPos,
        float aoeRadius,
        int damage,
        Sprite streakSprite,
        Sprite zoneSprite,
        Color tint,
        float delay = 0f)
    {
        EnsureRunner().StartCoroutine(SkyStarfallRoutine(impactPos, aoeRadius, damage, streakSprite, zoneSprite, tint, delay));
    }

    /// <summary>
    /// Erupts a line or pattern of Shadow Pillars out of the ground sequentially (Legendary Staff).
    /// </summary>
    public static void SpawnShadowPillarEruption(
        Vector2 pos,
        float aoeRadius,
        int damage,
        Sprite pillarSprite,
        Sprite poolSprite,
        float delay = 0f,
        float scale = 1.15f)
    {
        EnsureRunner().StartCoroutine(ShadowPillarRoutine(pos, aoeRadius, damage, pillarSprite, poolSprite, delay, scale));
    }

    /// <summary>
    /// Spawns a fast sweeping crescent slash wave for hybrid melee-caster scythe hits.
    /// </summary>
    public static void SpawnCrescentSlashVfx(Vector3 origin, Vector2 dir, float scale, Color primary, Color core, float swingSign = 1f)
    {
        EnsureRunner().StartCoroutine(CrescentSlashRoutine(origin, dir, scale, primary, core, swingSign));
    }

    private static IEnumerator CastSigilRoutine(Vector3 pos, float scale, Color col, float dur, int order, Sprite customSprite)
    {
        var go = new GameObject("MagicCastSigil");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * (scale * 0.35f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = customSprite != null ? customSprite : GetProceduralRuneRingSprite();
        sr.sortingOrder = order;
        sr.color = col;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            float s = Mathf.Lerp(scale * 0.35f, scale, ease);
            go.transform.localScale = new Vector3(s, s * 0.85f, 1f);
            go.transform.Rotate(0f, 0f, 180f * Time.deltaTime);
            sr.color = new Color(col.r, col.g, col.b, col.a * (1f - p * p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator ImpactRingRoutine(Vector3 pos, float endRadius, Color col, float dur, Sprite customSprite)
    {
        var go = new GameObject("MagicImpactRing");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = customSprite != null ? customSprite : GetProceduralRuneRingSprite();
        sr.sortingOrder = 20;
        sr.color = col;

        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            float s = Mathf.Lerp(endRadius * 0.25f, endRadius, ease);
            go.transform.localScale = new Vector3(s, s, 1f);
            go.transform.Rotate(0f, 0f, -140f * Time.deltaTime);
            sr.color = new Color(col.r, col.g, col.b, col.a * (1f - p));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static IEnumerator MagicBeamRoutine(
        Vector3 origin, Vector2 direction, float length, float width, int damage,
        Color outerColor, Color coreColor, float duration, ParticleShapeKind sparkShape)
    {
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Clip beam length against indestructible walls
        float actualLen = length;
        RaycastHit2D[] wallHits = Physics2D.RaycastAll(origin, dir, length);
        for (int i = 0; i < wallHits.Length; i++)
        {
            var c = wallHits[i].collider;
            if (c != null && !c.isTrigger && c.GetComponent<Indestructible>() != null)
            {
                actualLen = Mathf.Min(actualLen, Mathf.Max(0.8f, wallHits[i].distance));
                break;
            }
        }

        // Cast sigil at beam muzzle
        SpawnCastSigil(origin, width * 1.15f, outerColor, duration + 0.08f, 18);

        // Outer beam + inner bright core
        var beamRoot = new GameObject("MagicBeamVFX");
        beamRoot.transform.position = origin;
        beamRoot.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        var outerGo = new GameObject("OuterBeam");
        outerGo.transform.SetParent(beamRoot.transform, false);
        var outerSr = outerGo.AddComponent<SpriteRenderer>();
        outerSr.sprite = GetProceduralBeamSprite();
        outerSr.sortingOrder = 19;
        outerSr.color = outerColor;

        var coreGo = new GameObject("CoreBeam");
        coreGo.transform.SetParent(beamRoot.transform, false);
        var coreSr = coreGo.AddComponent<SpriteRenderer>();
        coreSr.sprite = GetProceduralBeamSprite();
        coreSr.sortingOrder = 20;
        coreSr.color = coreColor;

        // Damage all enemies along beam box
        Vector2 boxCenter = (Vector2)origin + dir * (actualLen * 0.5f);
        Vector2 boxSize = new Vector2(actualLen, Mathf.Max(0.65f, width * 0.72f));
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, angle);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                enemy.TakeDamage(damage);
                SpawnImpactBurst(col.transform.position, outerColor, coreColor, 10, sparkShape);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(damage);
                SpawnImpactBurst(col.transform.position, outerColor, coreColor, 8, sparkShape);
            }
        }

        // Emit sparkling particles along beam
        var ps = GetSharedParticleSystem(sparkShape);
        int steps = Mathf.Clamp(Mathf.RoundToInt(actualLen * 2.2f), 6, 20);
        for (int i = 0; i < steps; i++)
        {
            float d = (i / (float)steps) * actualLen;
            Vector3 pPos = origin + (Vector3)(dir * d);
            if (ps != null)
            {
                var ep = new ParticleSystem.EmitParams();
                ep.position = pPos + (Vector3)(Random.insideUnitCircle * (width * 0.25f));
                ep.velocity = (Vector3)(dir * Random.Range(1.5f, 4.5f) + Random.insideUnitCircle * 1.6f);
                ep.startSize = Random.Range(0.18f, 0.36f);
                ep.startLifetime = Random.Range(0.18f, 0.38f);
                ep.startColor = (i % 2 == 0) ? outerColor : coreColor;
                ps.Emit(ep, 1);
            }
        }
        SpawnImpactRing(origin + (Vector3)(dir * actualLen), width * 0.9f, outerColor, 0.22f);

        // Animate rapid beam snap-in and fade-out
        float t = 0f;
        while (t < duration && beamRoot != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float extend = Mathf.Clamp01(p / 0.20f);
            float fade = p > 0.35f ? 1f - Mathf.Clamp01((p - 0.35f) / 0.65f) : 1f;
            float wPulse = Mathf.Lerp(1.15f, 0.18f, p * p);

            outerGo.transform.localScale = new Vector3(actualLen * extend, width * wPulse, 1f);
            coreGo.transform.localScale = new Vector3(actualLen * extend, width * 0.45f * wPulse, 1f);
            outerSr.color = new Color(outerColor.r, outerColor.g, outerColor.b, outerColor.a * fade);
            coreSr.color = new Color(coreColor.r, coreColor.g, coreColor.b, coreColor.a * fade);
            yield return null;
        }

        if (beamRoot != null) Destroy(beamRoot);
    }

    private static IEnumerator GroundRuneDetonationRoutine(
        Vector2 center, float radius, float telegraphDuration, int damage,
        Color outerColor, Color coreColor, Sprite customRuneSprite,
        bool pullEnemiesSlightly, float energyBonusOnHit, ParticleShapeKind sparkShape)
    {
        var runeGo = new GameObject("GroundRuneDetonationVFX");
        runeGo.transform.position = center;
        float targetScale = radius * 1.15f;
        runeGo.transform.localScale = Vector3.one * (targetScale * 0.35f);

        var sr = runeGo.AddComponent<SpriteRenderer>();
        sr.sprite = customRuneSprite != null ? customRuneSprite : GetProceduralRuneRingSprite();
        sr.sortingOrder = 7;
        sr.color = new Color(outerColor.r, outerColor.g, outerColor.b, 0.85f);

        float t = 0f;
        while (t < telegraphDuration && runeGo != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.05f, telegraphDuration));
            float s = Mathf.Lerp(targetScale * 0.35f, targetScale, 1f - (1f - p) * (1f - p));
            runeGo.transform.localScale = new Vector3(s, s * 0.82f, 1f);
            runeGo.transform.Rotate(0f, 0f, 220f * Time.deltaTime);
            sr.color = Color.Lerp(outerColor, coreColor, p * 0.65f);
            yield return null;
        }

        // Erupt!
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        var damaged = new HashSet<GameObject>();
        int hitCount = 0;
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                hitCount++;
                if (pullEnemiesSlightly)
                {
                    Vector2 pull = (center - (Vector2)col.transform.position) * 0.32f;
                    col.transform.position += (Vector3)pull;
                }
                enemy.TakeDamage(damage);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                hitCount++;
                dummy.TakeDamage(damage);
            }
        }

        if (energyBonusOnHit > 0f && hitCount > 0 && PlayerEnergy.Instance != null)
        {
            PlayerEnergy.Instance.AddEnergy(energyBonusOnHit * hitCount);
        }

        SpawnImpactRing(center, radius * 1.35f, coreColor, 0.24f);
        SpawnImpactBurst(center, outerColor, coreColor, 20, sparkShape);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.32f);

        // Quick flash & fade out rune
        float fadeDur = 0.22f;
        t = 0f;
        while (t < fadeDur && runeGo != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / fadeDur);
            runeGo.transform.localScale = new Vector3(targetScale * (1f + p * 0.25f), targetScale * 0.82f * (1f + p * 0.25f), 1f);
            sr.color = new Color(coreColor.r, coreColor.g, coreColor.b, (1f - p) * 0.9f);
            yield return null;
        }
        if (runeGo != null) Destroy(runeGo);
    }

    private static IEnumerator SkyStarfallRoutine(
        Vector2 impactPos, float aoeRadius, int damage, Sprite streakSprite, Sprite zoneSprite, Color tint, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        // Brief ground celestial target seal
        SpawnCastSigil(impactPos, aoeRadius * 0.9f, tint, 0.24f, 7, zoneSprite);

        Vector2 startPos = impactPos + new Vector2(-2.8f, 5.2f);
        var starGo = new GameObject("CosmicStarfallLanceVFX");
        starGo.transform.position = startPos;
        starGo.transform.localScale = Vector3.one * 1.25f;
        var sr = starGo.AddComponent<SpriteRenderer>();
        sr.sprite = streakSprite != null ? streakSprite : GetProceduralOrbSprite();
        sr.sortingOrder = 21;
        sr.color = tint;

        Vector2 dir = (impactPos - startPos).normalized;
        if (streakSprite == null)
        {
            starGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        float flight = 0.16f;
        float t = 0f;
        while (t < flight && starGo != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / flight);
            starGo.transform.position = Vector2.Lerp(startPos, impactPos, p * p);
            yield return null;
        }
        if (starGo != null) Destroy(starGo);

        Collider2D[] hits = Physics2D.OverlapCircleAll(impactPos, aoeRadius);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                enemy.TakeDamage(damage);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(damage);
            }
        }

        SpawnImpactRing(impactPos, aoeRadius * 1.15f, tint, 0.24f);
        SpawnImpactBurst(impactPos, tint, Color.white, 16, ParticleShapeKind.SharpSpark);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.24f);
    }

    private static IEnumerator ShadowPillarRoutine(
        Vector2 pos, float aoeRadius, int damage, Sprite pillarSprite, Sprite poolSprite, float delay, float scale)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        // Dark shadow pool telegraph
        var poolGo = new GameObject("ShadowFissurePoolVFX");
        poolGo.transform.position = pos;
        poolGo.transform.localScale = Vector3.one * (0.85f * scale);
        var poolSr = poolGo.AddComponent<SpriteRenderer>();
        poolSr.sprite = poolSprite != null ? poolSprite : GetProceduralRuneRingSprite();
        poolSr.sortingOrder = 6;
        poolSr.color = new Color(0.18f, 0.05f, 0.32f, 0.88f);

        yield return new WaitForSeconds(0.08f);

        // Erupt towering Shadow Pillar
        var pillarGo = new GameObject("ShadowSpikePillarVFX");
        pillarGo.transform.position = pos + new Vector2(0f, 0.55f * scale);
        pillarGo.transform.localScale = new Vector3(0.95f * scale, 0.2f * scale, 1f);
        var pillarSr = pillarGo.AddComponent<SpriteRenderer>();
        pillarSr.sprite = pillarSprite != null ? pillarSprite : GetProceduralBeamSprite();
        pillarSr.sortingOrder = 20;
        pillarSr.color = new Color(0.62f, 0.25f, 1f, 0.96f);

        // Damage enemies in pillar radius
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, aoeRadius);
        var damaged = new HashSet<GameObject>();
        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i];
            if (col == null || damaged.Contains(col.gameObject)) continue;
            var enemy = col.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                damaged.Add(col.gameObject);
                enemy.TakeDamage(damage);
                continue;
            }
            var dummy = col.GetComponent<DummyTarget>();
            if (dummy != null)
            {
                damaged.Add(col.gameObject);
                dummy.TakeDamage(damage);
            }
        }

        SpawnImpactBurst(pos + new Vector2(0f, 0.35f), new Color(0.55f, 0.16f, 1f, 0.96f), new Color(0.12f, 0.04f, 0.22f, 0.95f), 14, ParticleShapeKind.FlameWisp);
        if (ScreenShakeManager.Instance != null) ScreenShakeManager.Instance.ShakeScreen(0.22f);

        float dur = 0.34f;
        float t = 0f;
        while (t < dur && pillarGo != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float rise = Mathf.Clamp01(p / 0.22f);
            float yScale = Mathf.Lerp(0.2f, 1.35f, 1f - (1f - rise) * (1f - rise)) * scale;
            float xScale = Mathf.Lerp(1.05f, 0.42f, p) * scale;
            pillarGo.transform.localScale = new Vector3(xScale, yScale, 1f);
            float alpha = p > 0.35f ? 1f - (p - 0.35f) / 0.65f : 1f;
            pillarSr.color = new Color(0.62f, 0.25f, 1f, 0.96f * alpha);
            if (poolSr != null) poolSr.color = new Color(0.18f, 0.05f, 0.32f, 0.85f * alpha);
            yield return null;
        }

        if (pillarGo != null) Destroy(pillarGo);
        if (poolGo != null) Destroy(poolGo);
    }

    private static IEnumerator CrescentSlashRoutine(Vector3 origin, Vector2 dir, float scale, Color primary, Color core, float swingSign)
    {
        Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        float baseAng = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        var go = new GameObject("ShadowCrescentSlashVFX");
        go.transform.position = origin + (Vector3)(d * 0.55f);
        go.transform.localScale = new Vector3(scale, scale * swingSign, 1f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, baseAng - 38f * swingSign);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetProceduralSlashArcSprite();
        sr.sortingOrder = 21;
        sr.color = primary;

        float dur = 0.18f;
        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            go.transform.rotation = Quaternion.Euler(0f, 0f, baseAng + Mathf.Lerp(-42f, 48f, ease) * swingSign);
            go.transform.position = origin + (Vector3)(d * Mathf.Lerp(0.45f, 0.95f, ease));
            sr.color = Color.Lerp(core, primary, p) * new Color(1f, 1f, 1f, 1f - p * p);
            yield return null;
        }
        if (go != null) Destroy(go);
    }
}
