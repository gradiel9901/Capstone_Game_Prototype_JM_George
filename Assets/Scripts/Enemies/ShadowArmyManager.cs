using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShadowArmyManager : MonoBehaviour
{
    private sealed class CorpseMarker
    {
        public GameObject markerObj;
        public Vector2 position;
        public float expiresAt;
        public float smokeTimer;
        public ShadowTemplateData template;
    }

    public static ShadowArmyManager Instance { get; private set; }

    public const int MaxActiveShadows = 12;

    private Material shadowMaterial;
    private Sprite shadowPillarSprite;
    private Sprite shadowPoolSprite;
    private Sprite shadowBoltSprite;
    private ParticleSystem ariseBurstParticles;
    private ParticleSystem residueSmokeParticles;

    private readonly List<CorpseMarker> corpseMarkers = new List<CorpseMarker>();
    private readonly List<ShadowSoldier> activeShadows = new List<ShadowSoldier>();

    public float NecromancyAuraRemaining { get; private set; }
    public float NecromancyAuraDuration { get; private set; } = 10f;
    public bool IsExtractionWindowActive => NecromancyAuraRemaining > 0f;
    public int ActiveShadowCount => activeShadows.Count;
    public int PendingResidueCount => corpseMarkers.Count;
    public Sprite ShadowBoltSprite => shadowBoltSprite;

    public static ShadowArmyManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("ShadowArmyManager");
        DontDestroyOnLoad(go);
        return go.AddComponent<ShadowArmyManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAssets();
    }

    public void ConfigureAssets(Material shadowMat, Sprite pillarSprite, Sprite poolSprite, Sprite boltSprite)
    {
        if (shadowMat != null) shadowMaterial = shadowMat;
        if (pillarSprite != null) shadowPillarSprite = pillarSprite;
        if (poolSprite != null) shadowPoolSprite = poolSprite;
        if (boltSprite != null) shadowBoltSprite = boltSprite;
    }

    private void LoadAssets()
    {
        if (shadowMaterial == null)
        {
            shadowMaterial = Resources.Load<Material>("VFX/SoloLevelingShadowMat");
            if (shadowMaterial == null)
            {
                Shader sh = Shader.Find("Custom/SoloLevelingShadow");
                if (sh != null) shadowMaterial = new Material(sh);
            }
        }
        if (shadowPillarSprite == null)
        {
            shadowPillarSprite = Resources.Load<Sprite>("VFX/LegendaryStaff_ShadowPillar");
        }
        if (shadowPoolSprite == null)
        {
            shadowPoolSprite = Resources.Load<Sprite>("VFX/ShadowPool");
        }
        if (shadowBoltSprite == null)
        {
            shadowBoltSprite = Resources.Load<Sprite>("VFX/BlackFlameBolt");
        }
        if (ariseBurstParticles == null)
        {
            ariseBurstParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "NecromancyAriseParticles",
                transform,
                ParticleShapeKind.FlameWisp,
                22
            );
        }
        if (residueSmokeParticles == null)
        {
            residueSmokeParticles = ParticleVfxFactory.CreateConfiguredParticleSystem(
                "ShadowResidueSmokeParticles",
                transform,
                ParticleShapeKind.FlameWisp,
                16
            );
        }
    }

    private static bool PlayerHasLegendaryStaff()
    {
        if (ActiveWeapon.Instance != null && ActiveWeapon.Instance.CurrentActiveWeapon is Staff st && st.IsLegendaryNecromancyStaff)
        {
            return true;
        }

        if (ActiveInventory.Instance != null)
        {
            Transform inv = ActiveInventory.Instance.transform;
            for (int i = 0; i < inv.childCount; i++)
            {
                var slot = inv.GetChild(i).GetComponentInChildren<InventorySlot>(true);
                WeaponInfo info = slot != null ? slot.GetWeaponInfo() : null;
                if (info != null && info.weaponPrefab != null)
                {
                    var staffComp = info.weaponPrefab.GetComponent<Staff>();
                    if (staffComp != null && staffComp.IsLegendaryNecromancyStaff)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private void Update()
    {
        if (NecromancyAuraRemaining > 0f)
        {
            NecromancyAuraRemaining = Mathf.Max(0f, NecromancyAuraRemaining - Time.deltaTime);
        }

        for (int i = corpseMarkers.Count - 1; i >= 0; i--)
        {
            var m = corpseMarkers[i];
            if (Time.time >= m.expiresAt)
            {
                if (m.markerObj != null) Destroy(m.markerObj);
                corpseMarkers.RemoveAt(i);
                continue;
            }

            if (m.markerObj != null)
            {
                float s = 0.72f + 0.10f * Mathf.Sin(Time.time * 4.8f + i);
                m.markerObj.transform.localScale = new Vector3(s, s, 1f);
            }

            m.smokeTimer -= Time.deltaTime;
            if (m.smokeTimer <= 0f)
            {
                m.smokeTimer = 0.14f;
                EmitResidueSmokeTick(m.position);
            }
        }
    }

    public void OnEnemyKilled(GameObject enemyObj, Vector3 deathPos, int enemyStartingHp)
    {
        if (enemyObj == null) return;
        if (!IsExtractionWindowActive && !PlayerHasLegendaryStaff()) return;

        ShadowTemplateData template = CaptureTemplate(enemyObj, enemyStartingHp);
        CorpseMarker marker = SpawnCorpseMarker(template, deathPos);

        // If killed while Necromancy Sovereign window is active, show shadow residue briefly then auto-Arise!
        if (IsExtractionWindowActive)
        {
            StartCoroutine(AutoExtractMarkerRoutine(marker));
        }
    }

    private IEnumerator AutoExtractMarkerRoutine(CorpseMarker marker)
    {
        yield return new WaitForSeconds(0.45f);
        if (marker == null || !corpseMarkers.Contains(marker)) yield break;

        corpseMarkers.Remove(marker);
        if (marker.markerObj != null) Destroy(marker.markerObj);
        SummonShadowFromTemplate(marker.template, marker.position);
    }

    public int CastNecromancyArise(Vector2 origin, float extractRadius = 15f, float auraDuration = 10f)
    {
        LoadAssets();
        NecromancyAuraDuration = Mathf.Max(1f, auraDuration);
        NecromancyAuraRemaining = NecromancyAuraDuration;

        int extracted = 0;
        for (int i = corpseMarkers.Count - 1; i >= 0; i--)
        {
            var marker = corpseMarkers[i];
            if (Vector2.Distance(origin, marker.position) <= extractRadius)
            {
                if (marker.markerObj != null) Destroy(marker.markerObj);
                corpseMarkers.RemoveAt(i);
                SummonShadowFromTemplate(marker.template, marker.position);
                extracted++;
            }
        }

        for (int i = 0; i < activeShadows.Count; i++)
        {
            if (activeShadows[i] != null) activeShadows[i].RestoreToFullVigor();
        }

        EmitShadowMonarchBurst(origin, 34);
        return extracted;
    }

    private CorpseMarker SpawnCorpseMarker(ShadowTemplateData template, Vector2 pos)
    {
        LoadAssets();
        var root = new GameObject("ShadowResidue_" + template.enemyName);
        root.transform.position = pos;

        // Ground shadow mist puddle
        if (shadowPoolSprite != null)
        {
            var pool = new GameObject("ResiduePool");
            pool.transform.SetParent(root.transform, false);
            pool.transform.localScale = new Vector3(0.68f, 0.45f, 1f);
            var poolSr = pool.AddComponent<SpriteRenderer>();
            poolSr.sprite = shadowPoolSprite;
            poolSr.sortingOrder = 7;
            poolSr.color = new Color(0.22f, 0.05f, 0.48f, 0.92f);
        }

        // Floating Solo Leveling shadow silhouette of the dead enemy waiting for "Arise"
        if (template.baseSprite != null)
        {
            var wisp = new GameObject("ResidueSilhouette");
            wisp.transform.SetParent(root.transform, false);
            wisp.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            wisp.transform.localScale = template.localScale.sqrMagnitude > 0.01f ? template.localScale * 0.85f : Vector3.one * 0.85f;
            var wispSr = wisp.AddComponent<SpriteRenderer>();
            wispSr.sprite = template.baseSprite;
            wispSr.sortingOrder = 10;
            wispSr.color = new Color(0.88f, 0.72f, 1f, 0.82f);
            if (shadowMaterial != null) wispSr.sharedMaterial = shadowMaterial;
        }

        EmitShadowMonarchBurst(pos, 14);
        var marker = new CorpseMarker
        {
            markerObj = root,
            position = pos,
            expiresAt = Time.time + 60f,
            smokeTimer = 0f,
            template = template
        };
        corpseMarkers.Add(marker);
        return marker;
    }

    private void EmitResidueSmokeTick(Vector2 origin)
    {
        if (residueSmokeParticles == null) return;
        for (int i = 0; i < 2; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = new Vector3(origin.x + Random.Range(-0.28f, 0.28f), origin.y + Random.Range(-0.15f, 0.15f), 0f);
            ep.velocity = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.75f, 1.85f), 0f);
            ep.startSize = Random.Range(0.20f, 0.38f);
            ep.startLifetime = Random.Range(0.42f, 0.78f);
            ep.startColor = (i == 0)
                ? new Color(0.06f, 0.02f, 0.16f, 0.95f)
                : new Color(0.56f, 0.18f, 1.0f, 0.92f);
            residueSmokeParticles.Emit(ep, 1);
        }
    }

    private void SummonShadowFromTemplate(ShadowTemplateData template, Vector2 pos)
    {
        LoadAssets();
        while (activeShadows.Count >= MaxActiveShadows && activeShadows.Count > 0)
        {
            ShadowSoldier oldest = activeShadows[0];
            activeShadows.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }

        var go = new GameObject("Shadow_" + template.enemyName);
        go.transform.position = pos;
        var soldier = go.AddComponent<ShadowSoldier>();
        int idx = activeShadows.Count;
        activeShadows.Add(soldier);
        soldier.Initialize(template, idx, shadowMaterial, shadowPoolSprite);
        SpawnArisePillarAt(pos);
    }

    public void UnregisterShadow(ShadowSoldier soldier)
    {
        if (soldier != null) activeShadows.Remove(soldier);
    }

    public void SpawnArisePillarAt(Vector2 pos)
    {
        LoadAssets();
        EmitShadowMonarchBurst(pos, 16);
        if (shadowPillarSprite == null) return;

        var pillar = new GameObject("ShadowArisePillarVFX");
        pillar.transform.position = pos + new Vector2(0f, 0.85f);
        pillar.transform.localScale = new Vector3(1.1f, 0.25f, 1f);
        var sr = pillar.AddComponent<SpriteRenderer>();
        sr.sprite = shadowPillarSprite;
        sr.sortingOrder = 21;
        sr.color = new Color(0.68f, 0.28f, 1f, 0.95f);
        StartCoroutine(AnimatePillarRoutine(pillar, sr));
    }

    private IEnumerator AnimatePillarRoutine(GameObject pillar, SpriteRenderer sr)
    {
        float dur = 0.52f;
        float t = 0f;
        while (t < dur && pillar != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float yScale = Mathf.Lerp(0.25f, 1.45f, Mathf.Sin(p * Mathf.PI * 0.5f));
            float xScale = Mathf.Lerp(1.2f, 0.55f, p);
            pillar.transform.localScale = new Vector3(xScale, yScale, 1f);
            if (sr != null)
            {
                float alpha = p < 0.35f ? 0.96f : Mathf.Lerp(0.96f, 0f, (p - 0.35f) / 0.65f);
                sr.color = new Color(0.68f, 0.28f, 1f, alpha);
            }
            yield return null;
        }
        if (pillar != null) Destroy(pillar);
    }

    private void EmitShadowMonarchBurst(Vector3 origin, int count)
    {
        if (ariseBurstParticles == null) return;
        for (int i = 0; i < count; i++)
        {
            var ep = new ParticleSystem.EmitParams();
            float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
            float speed = Random.Range(1.4f, 4.4f);
            ep.position = origin + new Vector3(Mathf.Cos(ang) * 0.35f, Random.Range(-0.2f, 0.3f), 0f);
            ep.velocity = new Vector3(Mathf.Cos(ang) * speed * 0.65f, Mathf.Abs(Mathf.Sin(ang)) * speed + 1.4f, 0f);
            ep.startSize = Random.Range(0.26f, 0.54f);
            ep.startLifetime = Random.Range(0.35f, 0.68f);
            ep.startColor = (i % 3 == 0)
                ? new Color(0.06f, 0.02f, 0.14f, 0.96f)
                : ((i % 3 == 1) ? new Color(0.56f, 0.18f, 1f, 0.95f) : new Color(0.18f, 0.62f, 1f, 0.95f));
            ariseBurstParticles.Emit(ep, 1);
        }
    }

    private static ShadowTemplateData CaptureTemplate(GameObject enemyObj, int startingHp)
    {
        var sr = enemyObj.GetComponent<SpriteRenderer>();
        var anim = enemyObj.GetComponent<Animator>();
        bool hasShooter = enemyObj.GetComponent<Shooter>() != null || enemyObj.GetComponent<Grape>() != null;
        return new ShadowTemplateData
        {
            enemyName = enemyObj.name.Replace("(Clone)", "").Trim(),
            baseSprite = sr != null ? sr.sprite : null,
            animatorController = anim != null ? anim.runtimeAnimatorController : null,
            localScale = enemyObj.transform.localScale,
            maxHealth = Mathf.Max(5, Mathf.RoundToInt(startingHp * 1.4f)),
            moveSpeed = 3.8f,
            isRanged = hasShooter,
            attackRange = hasShooter ? 6.5f : 1.3f,
            attackDamage = Mathf.Max(14, startingHp * 4),
            attackCooldown = hasShooter ? 1.05f : 0.78f,
            sortingLayerName = sr != null ? sr.sortingLayerName : "Default",
            sortingOrder = sr != null ? Mathf.Max(8, sr.sortingOrder + 2) : 8
        };
    }
}
