using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Atmospheric, narrative-driven visual overhaul for "Assets/Scenes/the holy knights.unity".
/// Transforms the flat green map into a moody Kingdom Quarantine Outpost bordering the cursed Weeping Mire,
/// while preserving all gameplay triggers, stairs, colliders, camera boundaries, and Mission 1 logic.
/// </summary>
public static class HolyKnightsSceneOverhaul
{
    private const string ScenePath = "Assets/Scenes/the holy knights.unity";
    private const string DressingRootName = "HolyKnights_NarrativeDressing";
    private const string SoftDecalPath = "Assets/Sprites/Props/MireSoftDecal.png";
    private const string FogWispPath = "Assets/Sprites/Props/MireFogWisp.png";

    [MenuItem("QUESTY/Overhaul Holy Knights Scene")]
    public static void Run()
    {
        EnsureProceduralDecalTextures();
        // Refresh BEFORE configuring importers so brand-new PNGs are registered in AssetDatabase
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        ConfigureNewPixelArtSprites();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[HolyKnightsSceneOverhaul] Could not open scene: " + ScenePath);
            return;
        }

        // 1. Clean up any previous overhaul root so this script is 100% idempotent
        var existingRoot = GameObject.Find(DressingRootName);
        if (existingRoot != null)
            UnityEngine.Object.DestroyImmediate(existingRoot);

        var root = new GameObject(DressingRootName);

        // 2. Fix stray black rectangle / broken tiles near (6..10, 4..6)
        FixDarkRectangleArtifacts();

        // 3. Upgrade Lighting & Global Atmosphere (Twilight Quarantine Outpost vs Weeping Mire)
        UpgradeSceneLightingAndFireflies();

        // 4. Load bespoke & existing pixel-art assets
        var tentSprite       = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/HolyOrderTent_PixelArt.png");
        var bannerSprite     = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/HolyOrderBanner_PixelArt.png");
        var watchtowerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Props/RuinedWatchtower_PixelArt.png");
        var softDecalSprite  = AssetDatabase.LoadAssetAtPath<Sprite>(SoftDecalPath);
        var fogWispSprite    = AssetDatabase.LoadAssetAtPath<Sprite>(FogWispPath);

        var brokenCartSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/DestroyedTown/Props/TownProp_BrokenCart.png");
        var fallenLogsSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/DestroyedTown/Props/TownProp_FallenLogs.png");
        var deadGuardSprite  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/DestroyedTown/Props/TownProp_DeadGuard.png");
        var deadArcherSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/DestroyedTown/Props/TownProp_DeadArcher.png");
        var ritualCircleSpr  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/VFX/LegendaryStaff_Arise_Circle.png");
        var shadowPoolSpr    = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/VFX/LegendaryStaff_ShadowPool.png");

        var torchPrefab      = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cosmetic/Torche.prefab");
        var soulTorchPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cosmetic/Soul Torche.prefab");
        var autumnTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Vegetations/Autumn Ruin Tree.prefab");
        var ruinTree1Prefab  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Vegetations/Ruin Tree1.prefab");
        var ruinTree2Prefab  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Vegetations/Ruin Tree2.prefab");
        var barrelPrefab     = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Barrels and Crates/Barrel 2.prefab");
        var cratePrefab      = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Barrels and Crates/Crate 1.prefab");

        var rubbleSprites = new List<Sprite>();
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/DestroyedTown/DestroyedRubble_Sheet.png"))
        {
            if (obj is Sprite s) rubbleSprites.Add(s);
        }

        // 5. Biome Ground Blending Decals (breaks up monotonous bright green grass!)
        var groundGroup = new GameObject("GroundBiomeBlending");
        groundGroup.transform.SetParent(root.transform, false);
        BuildBiomeGroundDecals(groundGroup.transform, softDecalSprite);

        // 6. Zone 1: Southern Kingdom Quarantine Checkpoint (y = -5 to -1.5)
        var z1 = new GameObject("Zone1_QuarantineCheckpoint");
        z1.transform.SetParent(root.transform, false);
        BuildZone1Checkpoint(z1.transform, bannerSprite, brokenCartSprite, torchPrefab, barrelPrefab, cratePrefab, softDecalSprite);

        // 7. Zone 2: Central Plateau — Holy Knights' Forward Command Camp (y = 0 to 4)
        var z2 = new GameObject("Zone2_HolyKnightsCamp");
        z2.transform.SetParent(root.transform, false);
        BuildZone2Camp(z2.transform, tentSprite, bannerSprite, fallenLogsSprite, deadGuardSprite, torchPrefab, autumnTreePrefab, softDecalSprite);

        // 8. Zone 3: Overgrown Ravine & Corrupted Trail (y = 6 to 13)
        var z3 = new GameObject("Zone3_CorruptedRavine");
        z3.transform.SetParent(root.transform, false);
        BuildZone3Ravine(z3.transform, bannerSprite, fallenLogsSprite, deadArcherSprite, soulTorchPrefab, ruinTree1Prefab, ruinTree2Prefab, rubbleSprites, softDecalSprite);

        // 9. Zone 4: West Watchtower Ruin & Obsidian Mana-Totem (x = -8..-1, y = 13..19)
        var z4 = new GameObject("Zone4_WestWatchtowerRuin");
        z4.transform.SetParent(root.transform, false);
        UpgradeZone4Watchtower(z4.transform, watchtowerSprite, ritualCircleSpr, shadowPoolSpr, soulTorchPrefab, ruinTree1Prefab, rubbleSprites, softDecalSprite);

        // 10. Zone 5: Stone Pilgrim Bridge & Weeping Mire Fog Bank (x = 3..9, y = 14..21)
        var z5 = new GameObject("Zone5_PilgrimBridgeAndFog");
        z5.transform.SetParent(root.transform, false);
        BuildZone5BridgeAndFog(z5.transform, bannerSprite, shadowPoolSpr, torchPrefab, rubbleSprites, softDecalSprite, fogWispSprite);

        // 11. Subtle Ambient Mire Mist across Zone B & C
        BuildAmbientMireMist(root.transform, fogWispSprite);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[HolyKnightsSceneOverhaul] Complete! Scene saved with narrative dressing, properly scaled pixel-art landmarks, and twilight-mire lighting.");
    }

    public static void FocusNorthZonesInSceneView()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.pivot = new Vector3(0.5f, 15.2f, 0f);
            sv.size = 7.5f;
            sv.orthographic = true;
            sv.Repaint();
        }
    }

    public static void FocusCampInSceneView()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.pivot = new Vector3(1.5f, 1.2f, 0f);
            sv.size = 6.5f;
            sv.orthographic = true;
            sv.Repaint();
        }
    }

    private static void EnsureProceduralDecalTextures()
    {
        EnsureRadialTexture(SoftDecalPath, 64, 2.2f);
        EnsureFogWispTexture(FogWispPath, 64);
    }

    private static void EnsureRadialTexture(string assetPath, int size, float falloffPow)
    {
        string full = Path.GetFullPath(assetPath);
        if (File.Exists(full)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(full));
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = Mathf.Pow(a, falloffPow);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        File.WriteAllBytes(full, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void EnsureFogWispTexture(string assetPath, int size)
    {
        string full = Path.GetFullPath(assetPath);
        if (File.Exists(full)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(full));
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx * 0.72f + dy * dy * 1.15f);
                float noise = Mathf.PerlinNoise(x * 0.11f + 3.1f, y * 0.11f + 7.4f);
                float a = Mathf.Clamp01(1f - d) * Mathf.Lerp(0.65f, 1f, noise);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        File.WriteAllBytes(full, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureNewPixelArtSprites()
    {
        // Proper pixel-art PPU so 64px banner = ~1.75u tall, 128px tent = ~3.4u wide, 128px watchtower = ~4.4u tall
        ConfigureSingleSprite("Assets/Sprites/Props/HolyOrderBanner_PixelArt.png", 36, FilterMode.Point, new Vector2(0.5f, 0.08f));
        ConfigureSingleSprite("Assets/Sprites/Props/HolyOrderTent_PixelArt.png", 38, FilterMode.Point, new Vector2(0.5f, 0.14f));
        ConfigureSingleSprite("Assets/Sprites/Props/RuinedWatchtower_PixelArt.png", 28, FilterMode.Point, new Vector2(0.5f, 0.10f));
        ConfigureSingleSprite(SoftDecalPath, 32, FilterMode.Bilinear, new Vector2(0.5f, 0.5f));
        ConfigureSingleSprite(FogWispPath, 32, FilterMode.Bilinear, new Vector2(0.5f, 0.5f));
    }

    private static void ConfigureSingleSprite(string assetPath, float ppu, FilterMode filter, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[HolyKnightsSceneOverhaul] TextureImporter not found for: " + assetPath);
            return;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = filter;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static void FixDarkRectangleArtifacts()
    {
        var tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>();
        int clearedTiles = 0;
        foreach (var tm in tilemaps)
        {
            if (tm.name == "Border" || tm.name == "Grass") continue;
            Vector3Int minC = tm.WorldToCell(new Vector3(4f, 3.5f, 0f));
            Vector3Int maxC = tm.WorldToCell(new Vector3(11f, 7.0f, 0f));
            for (int x = minC.x; x <= maxC.x; x++)
            {
                for (int y = minC.y; y <= maxC.y; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    var tile = tm.GetTile(cell);
                    if (tile == null) continue;
                    string tName = tile.name.ToLowerInvariant();
                    if (tName.Contains("black") || tName.Contains("void") || tName.Contains("dark") || tName.Contains("border"))
                    {
                        tm.SetTile(cell, null);
                        clearedTiles++;
                    }
                }
            }
            if (clearedTiles > 0) tm.RefreshAllTiles();
        }

        var srs = UnityEngine.Object.FindObjectsByType<SpriteRenderer>();
        foreach (var sr in srs)
        {
            Vector3 p = sr.transform.position;
            if (p.x >= 4.5f && p.x <= 11.5f && p.y >= 3.5f && p.y <= 6.8f)
            {
                if (sr.color.r < 0.12f && sr.color.g < 0.15f && sr.color.b < 0.12f && sr.color.a > 0.7f &&
                    !sr.name.ToLowerInvariant().Contains("tree") && !sr.name.ToLowerInvariant().Contains("boar"))
                {
                    sr.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void UpgradeSceneLightingAndFireflies()
    {
        // 1. Global Light 2D: Moody twilight-slate tint (readable yet dramatic!)
        var globalGo = GameObject.Find("Global Light 2D");
        if (globalGo != null)
        {
            var gl = globalGo.GetComponent<Light2D>();
            if (gl != null)
            {
                gl.color = new Color(0.58f, 0.64f, 0.74f, 1f);
                gl.intensity = 0.62f;
                EditorUtility.SetDirty(gl);
            }
        }

        // 2. Campfire Warm Point Light: Rich golden-amber sanctuary glow
        var campLightGo = GameObject.Find("Campfire_WarmPointLight2D");
        if (campLightGo != null)
        {
            var cl = campLightGo.GetComponent<Light2D>();
            if (cl != null)
            {
                cl.color = new Color(1.0f, 0.68f, 0.30f, 1f);
                cl.intensity = 1.95f;
                cl.pointLightInnerRadius = 1.8f;
                cl.pointLightOuterRadius = 7.6f;
                EditorUtility.SetDirty(cl);
            }
        }

        // 3. Obsidian Totem Light: Deep sinister violet-indigo
        var totemLightGo = GameObject.Find("TotemLight2D");
        if (totemLightGo != null)
        {
            var tl = totemLightGo.GetComponent<Light2D>();
            if (tl != null)
            {
                tl.color = new Color(0.66f, 0.22f, 1.0f, 1f);
                tl.intensity = 1.85f;
                tl.pointLightInnerRadius = 0.9f;
                tl.pointLightOuterRadius = 6.2f;
                EditorUtility.SetDirty(tl);
            }
        }

        // 4. Barricade Light: Sinister crimson-violet thorn glow
        var barrLightGo = GameObject.Find("BarricadeLight2D");
        if (barrLightGo != null)
        {
            var bl = barrLightGo.GetComponent<Light2D>();
            if (bl != null)
            {
                bl.color = new Color(0.76f, 0.22f, 0.90f, 1f);
                bl.intensity = 1.55f;
                bl.pointLightInnerRadius = 0.7f;
                bl.pointLightOuterRadius = 5.0f;
                EditorUtility.SetDirty(bl);
            }
        }

        // 5. Northeast Corruption Light: Subtle sickly violet-teal
        var neLightGo = GameObject.Find("NortheastCorruption_Light2D");
        if (neLightGo != null)
        {
            var nl = neLightGo.GetComponent<Light2D>();
            if (nl != null)
            {
                nl.color = new Color(0.55f, 0.24f, 0.88f, 1f);
                nl.intensity = 1.05f;
                nl.pointLightOuterRadius = 5.5f;
                EditorUtility.SetDirty(nl);
            }
        }

        // Disable hard 2D raycast shadows on Point Lights so no prefab ShadowCaster2D casts a hard vertical seam across the map
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light2D>())
        {
            if (l.lightType == Light2D.LightType.Point && l.shadowsEnabled)
            {
                l.shadowsEnabled = false;
                EditorUtility.SetDirty(l);
            }
        }

        // 6. Tone down oversized bright yellow Twinkle/Firefly particle systems
        var allPS = UnityEngine.Object.FindObjectsByType<ParticleSystem>();
        foreach (var ps in allPS)
        {
            string n = ps.name.ToLowerInvariant();
            if (n.Contains("twinkle") || n.Contains("firefl"))
            {
                var main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.82f, 0.45f, 0.38f),
                    new Color(0.68f, 0.86f, 0.92f, 0.28f));
                var em = ps.emission;
                em.rateOverTime = Mathf.Min(em.rateOverTime.constant, 6f);
                EditorUtility.SetDirty(ps);
            }
        }
    }

    private static void BuildBiomeGroundDecals(Transform parent, Sprite softDecal)
    {
        if (softDecal == null) return;

        Color campDirt     = new Color(0.24f, 0.18f, 0.12f, 0.32f);
        Color mireSlate    = new Color(0.11f, 0.16f, 0.20f, 0.40f);
        Color blightedSoil = new Color(0.17f, 0.10f, 0.24f, 0.44f);
        Color deepMire     = new Color(0.08f, 0.12f, 0.17f, 0.48f);

        // Campfire clearing & southern approach trampled dirt
        SpawnDecal(parent, "Dirt_CampCenter", softDecal, new Vector3(0.0f, 1.3f, 0f),  new Vector3(4.5f, 2.8f, 1f), campDirt, -1);
        SpawnDecal(parent, "Dirt_CampTent",   softDecal, new Vector3(3.9f, 1.8f, 0f),  new Vector3(3.8f, 2.6f, 1f), campDirt, -1);
        SpawnDecal(parent, "Dirt_SouthRoad",  softDecal, new Vector3(0.0f, -3.2f, 0f), new Vector3(2.4f, 3.8f, 1f), campDirt, -1);

        // Ravine transition from meadow into dark Weeping Mire
        SpawnDecal(parent, "Mire_Ravine1", softDecal, new Vector3(3.5f, 8.2f, 0f),  new Vector3(6.8f, 5.2f, 1f), mireSlate, -1);
        SpawnDecal(parent, "Mire_Ravine2", softDecal, new Vector3(4.2f, 11.4f, 0f), new Vector3(7.4f, 5.4f, 1f), mireSlate, -1);
        SpawnDecal(parent, "Mire_Ravine3", softDecal, new Vector3(0.2f, 12.6f, 0f), new Vector3(6.2f, 4.8f, 1f), deepMire, -1);

        // West Watchtower blighted cult ground
        SpawnDecal(parent, "Blight_Watchtower1", softDecal, new Vector3(-4.2f, 15.2f, 0f), new Vector3(7.5f, 6.2f, 1f), blightedSoil, -1);
        SpawnDecal(parent, "Blight_Watchtower2", softDecal, new Vector3(-6.0f, 17.2f, 0f), new Vector3(5.6f, 4.8f, 1f), deepMire, -1);

        // Stone Pilgrim Bridge & northern mire gloom
        SpawnDecal(parent, "Mire_BridgeSouth", softDecal, new Vector3(6.0f, 14.5f, 0f), new Vector3(6.8f, 4.8f, 1f), mireSlate, -1);
        SpawnDecal(parent, "Mire_BridgeNorth", softDecal, new Vector3(6.0f, 18.6f, 0f), new Vector3(8.5f, 5.5f, 1f), deepMire, -1);
    }

    private static void BuildZone1Checkpoint(Transform parent, Sprite banner, Sprite brokenCart,
        GameObject torchPrefab, GameObject barrelPrefab, GameObject cratePrefab, Sprite softDecal)
    {
        // Proud Holy Order War Banners flanking the southern quarantine approach
        SpawnProp(parent, "QuarantineBanner_West", banner, new Vector3(-1.35f, -2.75f, 0f), Vector3.one * 0.92f, 5, softDecal, 0.75f, false);
        SpawnProp(parent, "QuarantineBanner_East", banner, new Vector3(1.35f, -2.75f, 0f),  Vector3.one * 0.92f, 5, softDecal, 0.75f, false);

        // Overturned supply cart tucked cleanly on the east roadside (clear of trees & bushes)
        SpawnProp(parent, "AbandonedSupplyCart", brokenCart, new Vector3(2.85f, -3.55f, 0f), Vector3.one * 0.95f, 3, softDecal, 1.2f, true);

        // Warm checkpoint torches guiding Vael north up the ramp toward the camp
        SpawnTorchWithLight(parent, "CheckpointTorch_West", torchPrefab, new Vector3(-1.35f, -3.55f, 0f), new Color(1f, 0.66f, 0.28f, 1f), 1.30f, 4.4f);
        SpawnTorchWithLight(parent, "CheckpointTorch_East", torchPrefab, new Vector3(1.35f, -3.55f, 0f),  new Color(1f, 0.66f, 0.28f, 1f), 1.30f, 4.4f);

        if (barrelPrefab != null)
            SpawnPrefab(parent, "CheckpointBarrel_1", barrelPrefab, new Vector3(2.25f, -4.45f, 0f));
        if (cratePrefab != null)
            SpawnPrefab(parent, "CheckpointCrate_1", cratePrefab, new Vector3(-2.15f, -4.25f, 0f));
    }

    private static void BuildZone2Camp(Transform parent, Sprite tent, Sprite banner, Sprite fallenLogs, Sprite deadGuard,
        GameObject torchPrefab, GameObject autumnTreePrefab, Sprite softDecal)
    {
        // Bespoke Holy Order Command Pavilion Tent anchored cleanly on the open eastern plateau terrace!
        var tentGo = SpawnProp(parent, "HolyOrder_CommandTent", tent, new Vector3(4.35f, 1.35f, 0f), Vector3.one * 0.88f, 4, softDecal, 2.8f, true);
        if (tentGo != null)
        {
            var col = tentGo.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.size = new Vector2(2.3f, 1.15f);
                col.offset = new Vector2(0f, 0.65f);
            }
        }

        // Holy Order War Banners marking the High Church's forward camp
        SpawnProp(parent, "CampBanner_NorthWest", banner, new Vector3(-1.45f, 2.55f, 0f), Vector3.one * 0.95f, 5, softDecal, 0.78f, false);
        SpawnProp(parent, "CampBanner_NorthEast", banner, new Vector3(2.05f, 2.55f, 0f),  Vector3.one * 0.95f, 5, softDecal, 0.78f, false);
        SpawnProp(parent, "CampBanner_EastStairs", banner, new Vector3(7.15f, 0.95f, 0f), Vector3.one * 0.88f, 5, softDecal, 0.72f, false);

        // Campfire firewood / log seating
        SpawnProp(parent, "CampFirewood_Logs", fallenLogs, new Vector3(-1.35f, 0.35f, 0f), Vector3.one * 0.95f, 2, softDecal, 1.0f, false);

        // Camp perimeter torches lighting the plateau & stairs
        SpawnTorchWithLight(parent, "CampTorch_WestStairs", torchPrefab, new Vector3(-3.35f, -0.35f, 0f), new Color(1f, 0.68f, 0.30f, 1f), 1.25f, 4.2f);
        SpawnTorchWithLight(parent, "CampTorch_TentFront",  torchPrefab, new Vector3(6.15f, 1.35f, 0f),   new Color(1f, 0.68f, 0.30f, 1f), 1.30f, 4.5f);
        SpawnTorchWithLight(parent, "CampTorch_EastStairs", torchPrefab, new Vector3(9.35f, -0.35f, 0f),  new Color(1f, 0.68f, 0.30f, 1f), 1.25f, 4.2f);

        // Fallen Kingdom Vanguard soldier near eastern battle scars
        SpawnProp(parent, "FallenVanguard_EastRim", deadGuard, new Vector3(6.55f, 2.55f, 0f), Vector3.one * 1.05f, 2, softDecal, 0.85f, false);

        // Autumn/blighted border trees framing the northern edge (well clear of all knights!)
        if (autumnTreePrefab != null)
        {
            SpawnPrefab(parent, "CampBorderTree_NW", autumnTreePrefab, new Vector3(-4.65f, 4.65f, 0f));
            SpawnPrefab(parent, "CampBorderTree_NE", autumnTreePrefab, new Vector3(4.85f, 5.15f, 0f));
        }
    }

    private static void BuildZone3Ravine(Transform parent, Sprite banner, Sprite fallenLogs, Sprite deadArcher,
        GameObject soulTorchPrefab, GameObject ruinTree1Prefab, GameObject ruinTree2Prefab, List<Sprite> rubble, Sprite softDecal)
    {
        // Fallen Vanguard scout + tattered banner along the ravine trail (foreshadowing the missing vanguard!)
        SpawnProp(parent, "MissingVanguard_Body",  deadArcher, new Vector3(2.25f, 7.65f, 0f), Vector3.one * 1.0f, 2, softDecal, 0.85f, false);
        SpawnProp(parent, "FallenVanguard_Banner", banner,     new Vector3(1.55f, 7.95f, 0f), Vector3.one * 0.82f, 4, softDecal, 0.68f, false);

        // Cultist Soul Torches marking hostile territory in the ravine
        SpawnTorchWithLight(parent, "CultSoulTorch_Ravine1", soulTorchPrefab, new Vector3(1.45f, 9.65f, 0f),  new Color(0.54f, 0.34f, 1.0f, 1f), 1.35f, 4.6f);
        SpawnTorchWithLight(parent, "CultSoulTorch_Ravine2", soulTorchPrefab, new Vector3(5.75f, 12.15f, 0f), new Color(0.54f, 0.34f, 1.0f, 1f), 1.35f, 4.6f);

        // Fallen logs framing the overgrown ravine
        SpawnProp(parent, "RavineFallenLog_E", fallenLogs, new Vector3(6.65f, 9.85f, 0f), Vector3.one * 1.05f, 3, softDecal, 1.1f, false);

        // Twisted dead/ruin trees framing the ravine
        if (ruinTree1Prefab != null)
            SpawnPrefab(parent, "RavineRuinTree_W", ruinTree1Prefab, new Vector3(-0.95f, 10.65f, 0f));
        if (ruinTree2Prefab != null)
            SpawnPrefab(parent, "RavineRuinTree_E", ruinTree2Prefab, new Vector3(7.45f, 11.25f, 0f));

        // Scattered masonry rubble
        if (rubble.Count > 0)
        {
            SpawnProp(parent, "RavineRubble_1", rubble[0], new Vector3(2.85f, 9.05f, 0f), Vector3.one * 0.9f, 1, null, 0f, false);
            SpawnProp(parent, "RavineRubble_2", rubble[Mathf.Min(1, rubble.Count - 1)], new Vector3(4.95f, 12.65f, 0f), Vector3.one * 0.9f, 1, null, 0f, false);
            SpawnProp(parent, "RavineRubble_3", rubble[Mathf.Min(2, rubble.Count - 1)], new Vector3(0.85f, 12.55f, 0f), Vector3.one * 0.95f, 1, null, 0f, false);
        }
    }

    private static void UpgradeZone4Watchtower(Transform parent, Sprite watchtowerSprite,
        Sprite ritualCircle, Sprite shadowPool, GameObject soulTorchPrefab, GameObject ruinTree1Prefab,
        List<Sprite> rubble, Sprite softDecal)
    {
        // Upgrade the existing WestWatchtower_Ruin GameObject to use our bespoke crumbling stone tower sprite!
        var existingTower = GameObject.Find("WestWatchtower_Ruin");
        if (existingTower != null && watchtowerSprite != null)
        {
            var sr = existingTower.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = watchtowerSprite;
                sr.color = Color.white;
                sr.sortingOrder = 4;
            }
            existingTower.transform.position = new Vector3(-5.65f, 15.95f, 0f);
            existingTower.transform.localScale = Vector3.one * 0.76f;
            EditorUtility.SetDirty(existingTower);

            SpawnDecal(parent, "Watchtower_GroundShadow", softDecal, new Vector3(-5.65f, 16.05f, 0f), new Vector3(3.2f, 1.4f, 1f), new Color(0f, 0f, 0f, 0.45f), 0);
        }

        // Cult Ritual Circle tightly hugging ObsidianManaTotem (-4.0, 15.0)
        if (shadowPool != null)
            SpawnDecal(parent, "Totem_ShadowPool", shadowPool, new Vector3(-4.0f, 14.95f, 0f), Vector3.one * 1.35f, new Color(0.28f, 0.08f, 0.48f, 0.56f), 0);
        if (ritualCircle != null)
            SpawnDecal(parent, "Totem_RitualCircle", ritualCircle, new Vector3(-4.0f, 14.95f, 0f), Vector3.one * 0.92f, new Color(0.72f, 0.30f, 1.0f, 0.46f), 1);

        // 3 Cultist Soul Torches ringing the ritual site
        SpawnTorchWithLight(parent, "RitualSoulTorch_W", soulTorchPrefab, new Vector3(-5.55f, 15.15f, 0f), new Color(0.64f, 0.24f, 1.0f, 1f), 1.30f, 4.2f);
        SpawnTorchWithLight(parent, "RitualSoulTorch_E", soulTorchPrefab, new Vector3(-2.45f, 15.15f, 0f), new Color(0.64f, 0.24f, 1.0f, 1f), 1.30f, 4.2f);
        SpawnTorchWithLight(parent, "RitualSoulTorch_S", soulTorchPrefab, new Vector3(-4.00f, 13.45f, 0f), new Color(0.64f, 0.24f, 1.0f, 1f), 1.25f, 4.0f);

        if (ruinTree1Prefab != null)
            SpawnPrefab(parent, "WatchtowerRuinTree", ruinTree1Prefab, new Vector3(-7.65f, 15.65f, 0f));

        if (rubble.Count > 0)
        {
            SpawnProp(parent, "WatchtowerRubble_1", rubble[0], new Vector3(-4.85f, 16.25f, 0f), Vector3.one * 0.95f, 1, null, 0f, false);
            SpawnProp(parent, "WatchtowerRubble_2", rubble[Mathf.Min(1, rubble.Count - 1)], new Vector3(-2.95f, 16.45f, 0f), Vector3.one * 0.95f, 1, null, 0f, false);
            SpawnProp(parent, "WatchtowerRubble_3", rubble[Mathf.Min(2, rubble.Count - 1)], new Vector3(-5.25f, 14.15f, 0f), Vector3.one * 0.90f, 1, null, 0f, false);
            SpawnProp(parent, "WatchtowerRubble_4", rubble[0], new Vector3(-3.35f, 17.65f, 0f), Vector3.one * 1.05f, 1, null, 0f, false);
        }
    }

    private static void BuildZone5BridgeAndFog(Transform parent, Sprite banner, Sprite shadowPool,
        GameObject torchPrefab, List<Sprite> rubble, Sprite softDecal, Sprite fogWispSprite)
    {
        // Battered Holy Order Banners flanking the southern Stone Pilgrim Bridge approach (showing Lyra's vanguard crossed!)
        SpawnProp(parent, "BridgeBanner_West", banner, new Vector3(4.15f, 14.85f, 0f), Vector3.one * 0.92f, 5, softDecal, 0.75f, false);
        SpawnProp(parent, "BridgeBanner_East", banner, new Vector3(7.85f, 14.85f, 0f), Vector3.one * 0.92f, 5, softDecal, 0.75f, false);

        // Bridge approach torches (warm golden light contrasting the violet Cinder-Barricade ahead!)
        SpawnTorchWithLight(parent, "BridgeApproachTorch_W", torchPrefab, new Vector3(4.25f, 15.65f, 0f), new Color(1f, 0.66f, 0.28f, 1f), 1.30f, 4.4f);
        SpawnTorchWithLight(parent, "BridgeApproachTorch_E", torchPrefab, new Vector3(7.75f, 15.65f, 0f), new Color(1f, 0.66f, 0.28f, 1f), 1.30f, 4.4f);

        // Dark corruption pool bleeding under the Cinder-Barricade
        if (shadowPool != null)
            SpawnDecal(parent, "Barricade_CorruptionPool", shadowPool, new Vector3(6.0f, 16.95f, 0f), new Vector3(2.8f, 1.7f, 1f), new Color(0.32f, 0.08f, 0.42f, 0.62f), 1);

        if (rubble.Count > 0)
        {
            SpawnProp(parent, "BridgeRubble_1", rubble[0], new Vector3(4.45f, 17.55f, 0f), Vector3.one * 0.95f, 1, null, 0f, false);
            SpawnProp(parent, "BridgeRubble_2", rubble[Mathf.Min(1, rubble.Count - 1)], new Vector3(7.55f, 17.65f, 0f), Vector3.one * 0.95f, 1, null, 0f, false);
        }

        // Dense Weeping Mire Fog Curtain north of the Stone Bridge (where Lyra's squad vanished!)
        CreateFogParticleSystem(parent, "NorthBridge_FogCurtainPS", fogWispSprite,
            new Vector3(4.5f, 19.6f, 0f), new Vector3(16f, 3.2f, 1f),
            new Color(0.56f, 0.62f, 0.78f, 0.26f), 10f, 3.4f, 5.2f, 15);
    }

    private static void BuildAmbientMireMist(Transform parent, Sprite fogWispSprite)
    {
        CreateFogParticleSystem(parent, "WeepingMire_GroundMistPS", fogWispSprite,
            new Vector3(0.5f, 12.8f, 0f), new Vector3(20f, 11f, 1f),
            new Color(0.52f, 0.56f, 0.72f, 0.14f), 8f, 3.0f, 4.8f, 14);
    }

    private static void CreateFogParticleSystem(Transform parent, string name, Sprite wispSprite,
        Vector3 pos, Vector3 boxScale, Color color, float rate, float minSize, float maxSize, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 10.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxScale;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, -0.12f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        colLife.color = grad;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sortingOrder = sortingOrder;
        var mat = new Material(Shader.Find("Sprites/Default"));
        if (wispSprite != null && wispSprite.texture != null)
            mat.mainTexture = wispSprite.texture;
        rend.sharedMaterial = mat;
    }

    private static GameObject SpawnProp(Transform parent, string name, Sprite sprite, Vector3 pos, Vector3 scale,
        int sortingOrder, Sprite shadowSprite, float shadowWidth, bool addCollider)
    {
        if (sprite == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        if (addCollider)
        {
            var col = go.AddComponent<BoxCollider2D>();
            var b = sprite.bounds;
            col.size = new Vector2(b.size.x * 0.72f, Mathf.Max(0.45f, b.size.y * 0.35f));
            col.offset = new Vector2(0f, b.min.y + col.size.y * 0.5f);
        }

        if (shadowSprite != null && shadowWidth > 0.05f)
        {
            SpawnDecal(parent, name + "_Shadow", shadowSprite, pos + new Vector3(0f, -0.05f, 0f),
                new Vector3(shadowWidth, shadowWidth * 0.42f, 1f), new Color(0f, 0f, 0f, 0.42f), 0);
        }
        return go;
    }

    private static void SpawnDecal(Transform parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
    {
        if (sprite == null) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private static void SpawnPrefab(Transform parent, string name, GameObject prefab, Vector3 pos)
    {
        if (prefab == null) return;
        var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (inst == null) return;
        inst.name = name;
        inst.transform.position = pos;
    }

    private static void SpawnTorchWithLight(Transform parent, string name, GameObject torchPrefab, Vector3 pos,
        Color lightColor, float intensity, float outerRadius)
    {
        GameObject holder;
        if (torchPrefab != null)
        {
            holder = PrefabUtility.InstantiatePrefab(torchPrefab, parent) as GameObject;
            holder.name = name;
            holder.transform.position = pos;
        }
        else
        {
            holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = pos;
        }

        var light = holder.GetComponentInChildren<Light2D>();
        if (light == null)
        {
            var lgo = new GameObject(name + "_Light2D");
            lgo.transform.SetParent(holder.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            light = lgo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
        }
        light.color = lightColor;
        light.intensity = intensity;
        light.pointLightInnerRadius = 0.35f;
        light.pointLightOuterRadius = outerRadius;
    }
}
