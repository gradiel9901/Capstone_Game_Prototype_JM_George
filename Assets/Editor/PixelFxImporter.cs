using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Exports any effect from the local .tools/pixelfx checkout (244 code-driven pixel-art VFX)
/// and imports its sprite sheet + JSON metadata into Unity as a sliced Sprite, AnimationClip,
/// AnimatorController, and ready-to-use Prefab.
/// </summary>
public static class PixelFxImporter
{
    private const string ToolRootRel     = ".tools/pixelfx";
    private const string SpritesOutDir   = "Assets/Sprites/VFX/PixelFX";
    private const string AnimsOutDir     = "Assets/Animations/PixelFX";
    private const string PrefabsOutDir   = "Assets/Resources/PixelFX";

    /// <summary>
    /// Batch-exports the full unique PixelFX VFX suite for Basic Sword, Epic Sword, and Legendary Sword.
    /// </summary>
    [MenuItem("QUESTY/PixelFX/Build All Sword VFX Pack")]
    public static void BuildAllSwordVfxPack()
    {
        const string steelPalette     = "{\"palette\":[\"#0c1a2e\",\"#1f4b7a\",\"#4fa3e0\",\"#a8e0ff\",\"#ffffff\"]}";
        const string darkFlamePalette = "{\"palette\":[\"#12041c\",\"#4a0d4e\",\"#b81d6a\",\"#ff4d88\",\"#ffd6e8\",\"#ffffff\"]}";
        const string holyGoldPalette  = "{\"palette\":[\"#3b2204\",\"#8c5a0b\",\"#e5a922\",\"#ffe066\",\"#fff7cc\",\"#ffffff\"]}";

        var jobs = new (string id, string opts, float ppu, int order, string name)[]
        {
            // BASIC SWORD (Disciplined Steel & Azure — 3-Hit Knight Style)
            ("melee/sword-slash",    steelPalette, 48f, 16, "Sword_Basic_Hit1_Slash"),
            ("melee/uppercut",       steelPalette, 48f, 16, "Sword_Basic_Hit2_Uppercut"),
            ("melee/thrust",         steelPalette, 48f, 16, "Sword_Basic_Hit3_Thrust"),
            ("melee/heavy-cleave",   steelPalette, 44f, 16, "Sword_Basic_SkillQ_Cleave"),
            ("melee/spin-slash",     steelPalette, 46f, 16, "Sword_Basic_SkillE_Whirlwind"),

            // EPIC SWORD (Dual Cutlasses — 5-Hit Dark-Flame Assassin Style)
            ("melee/double-slash",   darkFlamePalette, 44f, 16, "Sword_Epic_Hit1_DoubleSlash"),
            ("melee/dagger-flurry",  darkFlamePalette, 44f, 16, "Sword_Epic_Hit2_Flurry"),
            ("melee/claw-swipe",     darkFlamePalette, 44f, 16, "Sword_Epic_Hit3_ClawDash"),
            ("melee/spin-slash",     darkFlamePalette, 44f, 16, "Sword_Epic_Hit4_SpinCut"),
            ("shadow/dark-explosion",darkFlamePalette, 52f, 17, "Sword_Epic_Hit5_DarkExplosion"),
            ("melee/scythe-reap",    darkFlamePalette, 42f, 16, "Sword_Epic_SkillQ_DarkReap"),
            ("shadow/shadow-flames", darkFlamePalette, 44f, 15, "Sword_Epic_SkillE_BlackFlame"),

            // LEGENDARY SWORD (Excalibur Greatsword — 4-Hit Radiant Sovereign Style)
            ("melee/spear-sweep",    holyGoldPalette, 42f, 16, "Sword_Leg_Hit1_Sweep"),
            ("melee/double-slash",   holyGoldPalette, 40f, 16, "Sword_Leg_Hit2_Cross"),
            ("melee/heavy-cleave",   holyGoldPalette, 40f, 16, "Sword_Leg_Hit3_SacredCleave"),
            ("holy/smite",           holyGoldPalette, 44f, 18, "Sword_Leg_Hit4_Smite"),
            ("holy/holy-pillar",     holyGoldPalette, 48f, 17, "Sword_Leg_Hit4_Pillar"),
            ("holy/heal-aoe",        holyGoldPalette, 46f, 15, "Sword_Leg_SkillQ_HolyLight"),
            ("holy/resurrection",    holyGoldPalette, 44f, 17, "Sword_Leg_SkillE_SeraphWings"),

            // SHARED CRISP IMPACT
            ("impacts/critical-hit", null, 48f, 19, "Sword_Impact_Crit"),
        };

        int ok = 0;
        for (int i = 0; i < jobs.Length; i++)
        {
            var j = jobs[i];
            var prefab = ExportAndImport(j.id, j.opts, j.ppu, j.order, j.name);
            if (prefab != null) ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PixelFxImporter] Built Sword VFX Pack: {ok}/{jobs.Length} prefabs in {PrefabsOutDir}");
    }

    /// <summary>
    /// Batch-exports the full unique PixelFX VFX suite for Basic Bow, Epic Bow (Silver Bolts / Demon Hour),
    /// and Legendary Bow (Weeping Goddess Mireth / Blood Soaked).
    /// </summary>
    [MenuItem("QUESTY/PixelFX/Build All Bow VFX Pack")]
    public static void BuildAllBowVfxPack()
    {
        const string rangerWindPal = "{\"palette\":[\"#0b2416\",\"#1f6b3e\",\"#4ad47a\",\"#b8ffca\",\"#ffffff\"]}";
        const string fireFanPal    = "{\"palette\":[\"#2e0904\",\"#8c2309\",\"#e85a12\",\"#ffb833\",\"#fff3b0\",\"#ffffff\"]}";
        const string silverPal     = "{\"palette\":[\"#0d1828\",\"#2d4f7c\",\"#7fb6e8\",\"#d8f2ff\",\"#ffffff\"]}";
        const string demonPal      = "{\"palette\":[\"#14031c\",\"#580a4c\",\"#c81868\",\"#ff4d8c\",\"#ffd0e4\",\"#ffffff\"]}";
        const string mirethPal     = "{\"palette\":[\"#072618\",\"#14663c\",\"#34c974\",\"#9effb8\",\"#fff8cc\",\"#ffffff\"]}";
        const string bloodPal      = "{\"palette\":[\"#140004\",\"#520410\",\"#a80c22\",\"#f0243c\",\"#ff94a0\",\"#ffffff\"]}";

        var jobs = new (string id, string opts, float ppu, int order, string name)[]
        {
            // BASIC BOW (Forest Ranger + Burning Volley)
            ("melee/thrust",              rangerWindPal, 54f, 16, "Bow_Basic_ShotFlash"),
            ("status/haste",              rangerWindPal, 46f, 15, "Bow_Basic_RollWind"),
            ("projectiles/muzzle-shotgun",fireFanPal,    46f, 17, "Bow_Basic_FireFan"),

            // EPIC BOW (Silver Bolts & Demon Hour)
            ("projectiles/muzzle-pistol", silverPal, 48f, 17, "Bow_Epic_MuzzleFlash"),
            ("arcane/mana-burst",         silverPal, 50f, 17, "Bow_Epic_SilverSurge"),
            ("holy/smite",                silverPal, 48f, 19, "Bow_Epic_ExorciseSmite"),
            ("explosions/plasma-explosion",demonPal, 50f, 18, "Bow_Epic_DemonBlastImpact"),
            ("projectiles/muzzle-shotgun",demonPal,  44f, 18, "Bow_Epic_DemonMuzzle"),
            ("shadow/hex-sigil",          demonPal,  44f, 16, "Bow_Epic_DemonSigil"),

            // LEGENDARY BOW (Weeping Goddess Mireth + Blood Soaked Sovereign)
            ("projectiles/muzzle-pistol", mirethPal, 44f, 17, "Bow_Leg_MirethShot"),
            ("nature/thorns",             mirethPal, 48f, 16, "Bow_Leg_MirethThorns"),
            ("nature/healing-bloom",      mirethPal, 44f, 17, "Bow_Leg_MirethBloom"),
            ("nature/root-snare",         mirethPal, 48f, 18, "Bow_Leg_MirethRoot"),
            ("holy/heal-aoe",             mirethPal, 46f, 15, "Bow_Leg_MirethSanctuary"),
            ("projectiles/muzzle-shotgun",bloodPal,  42f, 18, "Bow_Leg_BloodMuzzle"),
            ("melee/scythe-reap",         bloodPal,  44f, 18, "Bow_Leg_BloodSlash"),
            ("shadow/grasping-hands",     bloodPal,  46f, 17, "Bow_Leg_BloodHands"),
            ("shadow/shadow-tendrils",    bloodPal,  46f, 18, "Bow_Leg_BloodTendrils"),
            ("shadow/dark-explosion",     bloodPal,  48f, 19, "Bow_Leg_BloodExplosion"),
            ("shadow/life-steal",         bloodPal,  50f, 19, "Bow_Leg_BloodDrain"),
        };

        int ok = 0;
        for (int i = 0; i < jobs.Length; i++)
        {
            var j = jobs[i];
            var prefab = ExportAndImport(j.id, j.opts, j.ppu, j.order, j.name);
            if (prefab != null) ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PixelFxImporter] Built Bow VFX Pack: {ok}/{jobs.Length} prefabs in {PrefabsOutDir}");
    }

    /// <summary>
    /// Batch-exports the full unique PixelFX VFX suite for Basic Staff (Arcane Mage),
    /// Epic Staff (Cosmic Sovereign), and Legendary Staff (Shadow Monarch Necromancer).
    /// </summary>
    [MenuItem("QUESTY/PixelFX/Build All Staff VFX Pack")]
    public static void BuildAllStaffVfxPack()
    {
        const string arcanePal  = "{\"palette\":[\"#0a1a38\",\"#1e4e9e\",\"#45c8ff\",\"#b8f4ff\",\"#ffffff\"]}";
        const string cosmicPal  = "{\"palette\":[\"#14082b\",\"#4a1d7a\",\"#a83be0\",\"#ff78c4\",\"#ffe680\",\"#ffffff\"]}";
        const string monarchPal = "{\"palette\":[\"#050412\",\"#1c0c42\",\"#521eb8\",\"#3888ff\",\"#a8d8ff\",\"#ffffff\"]}";

        var jobs = new (string id, string opts, float ppu, int order, string name)[]
        {
            // BASIC STAFF (Arcane Mage)
            ("arcane/mana-burst",          arcanePal,  48f, 17, "Staff_Basic_ArcaneBurst"),
            ("arcane/rune-circle",         arcanePal,  44f, 14, "Staff_Basic_RuneCircle"),
            ("arcane/magic-circle-cast",   arcanePal,  48f, 17, "Staff_Basic_MagicCast"),
            ("arcane/blink-out",           arcanePal,  48f, 17, "Staff_Basic_BlinkOut"),
            ("arcane/blink-in",            arcanePal,  48f, 17, "Staff_Basic_BlinkIn"),

            // EPIC STAFF (Cosmic / Astral Sovereign)
            ("arcane/spell-charge",        cosmicPal,  46f, 17, "Staff_Epic_StarCharge"),
            ("arcane/mana-burst",          cosmicPal,  46f, 17, "Staff_Epic_StarBurst"),
            ("arcane/star-fall",           cosmicPal,  44f, 18, "Staff_Epic_StarFall"),
            ("shadow/black-hole",          cosmicPal,  44f, 16, "Staff_Epic_BlackHole"),
            ("explosions/implosion",       cosmicPal,  46f, 18, "Staff_Epic_Implosion"),
            ("explosions/plasma-explosion",cosmicPal,  46f, 19, "Staff_Epic_PlasmaSupernova"),
            ("arcane/arcane-beam",         cosmicPal,  44f, 18, "Staff_Epic_CosmicBeam"),
            ("explosions/big-explosion",   cosmicPal,  46f, 20, "Staff_Epic_ExtinctionBlast"),

            // LEGENDARY STAFF (Shadow Monarch / Solo-Leveling Necromancer)
            ("melee/scythe-reap",          monarchPal, 42f, 18, "Staff_Leg_ScytheReap"),
            ("shadow/soul-drain",          monarchPal, 46f, 18, "Staff_Leg_SoulDrain"),
            ("shadow/shadow-tendrils",     monarchPal, 44f, 17, "Staff_Leg_ShadowTendrils"),
            ("shadow/grasping-hands",      monarchPal, 44f, 17, "Staff_Leg_GraspingHands"),
            ("shadow/hex-sigil",           monarchPal, 44f, 16, "Staff_Leg_HexSigil"),
            ("shadow/necro-skulls",        monarchPal, 44f, 18, "Staff_Leg_NecroSkulls"),
            ("shadow/eclipse",             monarchPal, 42f, 19, "Staff_Leg_Eclipse"),
            ("shadow/dark-explosion",      monarchPal, 46f, 20, "Staff_Leg_DarkExplosion"),
            ("lightning/lightning-strike", monarchPal, 46f, 20, "Staff_Leg_AbyssStrike"),
            ("shadow/shadow-flames",       monarchPal, 44f, 17, "Staff_Leg_ShadowFlames"),
            ("arcane/magic-circle-cast",   monarchPal, 42f, 19, "Staff_Leg_AriseCast"),
        };

        int ok = 0;
        for (int i = 0; i < jobs.Length; i++)
        {
            var j = jobs[i];
            var prefab = ExportAndImport(j.id, j.opts, j.ppu, j.order, j.name);
            if (prefab != null) ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PixelFxImporter] Built Staff VFX Pack: {ok}/{jobs.Length} prefabs in {PrefabsOutDir}");
    }

    /// <summary>
    /// Batch-exports the 4-Spirit PixelFX VFX suite for Mythical weapon: Spirit Walker's Stone
    /// (Tiger=Yellow, Turtle=Green, Bear=Blue, Phoenix=Red).
    /// </summary>
    [MenuItem("QUESTY/PixelFX/Build Spirit Walker VFX Pack")]
    public static void BuildSpiritWalkerVfxPack()
    {
        const string tigerPal   = "{\"palette\":[\"#2e1800\",\"#995400\",\"#ffae19\",\"#ffee66\",\"#ffffff\"]}";
        const string turtlePal  = "{\"palette\":[\"#042412\",\"#0f6b3a\",\"#2ee87a\",\"#a8ffd0\",\"#ffffff\"]}";
        const string bearPal    = "{\"palette\":[\"#061436\",\"#1648a8\",\"#3b9eff\",\"#b8ecff\",\"#ffffff\"]}";
        const string phoenixPal = "{\"palette\":[\"#2e0404\",\"#99120e\",\"#ff3b1f\",\"#ffaa33\",\"#fff2a6\",\"#ffffff\"]}";

        var jobs = new (string id, string opts, float ppu, int order, string name)[]
        {
            // TIGER SPIRIT (Yellow — Swift Feral Double-Claw)
            ("melee/claw-swipe",        tigerPal,   44f, 18, "Spirit_Tiger_Claw"),
            ("melee/dagger-flurry",     tigerPal,   44f, 18, "Spirit_Tiger_Flurry"),

            // TURTLE SPIRIT (Green — Protective Carapace & Vitality Ring, NO flowers/swords!)
            ("holy/heal-aoe",           turtlePal,  46f, 16, "Spirit_Turtle_Shield"),
            ("arcane/rune-circle",      turtlePal,  44f, 15, "Spirit_Turtle_Ward"),

            // BEAR SPIRIT (Blue — Unyielding Brute Force Slam & Stun, NO sky lightning!)
            ("impacts/ground-slam",     bearPal,    46f, 18, "Spirit_Bear_Smash"),
            ("impacts/blunt-hit",       bearPal,    44f, 18, "Spirit_Bear_Blunt"),
            ("impacts/crit-hit",        bearPal,    54f, 20, "Spirit_Bear_Stun"),

            // PHOENIX SPIRIT (Red — Purifying Burning Aura, Flame Cone & Fire Vortex, NO church beams!)
            ("fire/fire-ring",          phoenixPal, 46f, 16, "Spirit_Phoenix_Aura"),
            ("fire/flame-pillar",       phoenixPal, 46f, 18, "Spirit_Phoenix_Breath"),
            ("fire/fire-tornado",       phoenixPal, 44f, 19, "Spirit_Phoenix_Vortex"),
        };

        int ok = 0;
        for (int i = 0; i < jobs.Length; i++)
        {
            var j = jobs[i];
            var prefab = ExportAndImport(j.id, j.opts, j.ppu, j.order, j.name);
            if (prefab != null) ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PixelFxImporter] Built Spirit Walker VFX Pack: {ok}/{jobs.Length} prefabs in {PrefabsOutDir}");
    }

    /// <summary>
    /// Renders a pixelfx effect via Node.js (.tools/pixelfx/tools/render.mjs --sheet) and imports it into Unity.
    /// Returns the created Prefab asset (or null on failure).
    /// </summary>
    public static GameObject ExportAndImport(
        string effectId,
        string optsJson = null,
        float ppu = 32f,
        int sortingOrder = 10,
        string customName = null)
    {
        if (string.IsNullOrWhiteSpace(effectId))
        {
            Debug.LogError("[PixelFxImporter] effectId is empty (example: \"fire/campfire\").");
            return null;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string renderScript = Path.Combine(projectRoot, ToolRootRel, "tools", "render.mjs");
        if (!File.Exists(renderScript))
        {
            Debug.LogError("[PixelFxImporter] Missing pixelfx tool at: " + renderScript);
            return null;
        }

        string tempOut = Path.Combine(Path.GetTempPath(), "questy_pixelfx_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempOut);

        try
        {
            string args = $"\"{renderScript}\" {effectId.Trim()} --sheet --no-actor --out \"{tempOut}\"";
            if (!string.IsNullOrWhiteSpace(optsJson))
            {
                string escapedOpts = optsJson.Replace("\"", "\\\"");
                args += $" --opts \"{escapedOpts}\"";
            }

            var psi = new ProcessStartInfo
            {
                FileName = "node",
                Arguments = args,
                WorkingDirectory = Path.Combine(projectRoot, ToolRootRel),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit(30000);

                if (proc.ExitCode != 0)
                {
                    Debug.LogError($"[PixelFxImporter] pixelfx render failed ({proc.ExitCode}) for '{effectId}':\n{stderr}\n{stdout}");
                    return null;
                }
            }

            // Locate generated <name>.png and <name>.json inside tempOut/<category>/<name>/
            string jsonFile = Directory.GetFiles(tempOut, "*.json", SearchOption.AllDirectories).FirstOrDefault();
            if (string.IsNullOrEmpty(jsonFile))
            {
                Debug.LogError($"[PixelFxImporter] No .json sheet metadata found after rendering '{effectId}'.");
                return null;
            }

            string pngFile = Path.ChangeExtension(jsonFile, ".png");
            if (!File.Exists(pngFile))
            {
                Debug.LogError($"[PixelFxImporter] Expected sheet PNG next to JSON: {pngFile}");
                return null;
            }

            string safeBaseName = string.IsNullOrWhiteSpace(customName)
                ? SanitizeAssetName(effectId.Replace('/', '_'))
                : SanitizeAssetName(customName);

            EnsureFolder(SpritesOutDir);
            string destPngAsset = $"{SpritesOutDir}/{safeBaseName}.png";
            string destPngFull  = Path.Combine(projectRoot, destPngAsset);
            File.Copy(pngFile, destPngFull, true);

            string jsonText = File.ReadAllText(jsonFile);
            AssetDatabase.ImportAsset(destPngAsset, ImportAssetOptions.ForceUpdate);

            return ImportSheetFromJsonText(destPngAsset, jsonText, safeBaseName, ppu, sortingOrder);
        }
        finally
        {
            try { if (Directory.Exists(tempOut)) Directory.Delete(tempOut, true); } catch { }
        }
    }

    /// <summary>
    /// Imports an already-exported pixelfx PNG + JSON pair into Unity.
    /// </summary>
    public static GameObject ImportSheet(string pngAssetPath, string jsonFilePath, float ppu = 32f, int sortingOrder = 10)
    {
        if (!File.Exists(jsonFilePath))
        {
            Debug.LogError("[PixelFxImporter] JSON file not found: " + jsonFilePath);
            return null;
        }
        string baseName = SanitizeAssetName(Path.GetFileNameWithoutExtension(pngAssetPath));
        string jsonText = File.ReadAllText(jsonFilePath);
        return ImportSheetFromJsonText(pngAssetPath, jsonText, baseName, ppu, sortingOrder);
    }

    private static GameObject ImportSheetFromJsonText(
        string pngAssetPath,
        string jsonText,
        string baseName,
        float ppu,
        int sortingOrder)
    {
        var root = JObject.Parse(jsonText);
        var framesArr = root["frames"] as JArray;
        if (framesArr == null || framesArr.Count == 0)
        {
            Debug.LogError("[PixelFxImporter] JSON contains no frames.");
            return null;
        }

        int texW = root["meta"]?["size"]?["w"]?.Value<int>() ?? 0;
        int texH = root["meta"]?["size"]?["h"]?.Value<int>() ?? 0;
        var pfx  = root["meta"]?["pixelfx"];

        float fps  = pfx?["fps"]?.Value<float>() ?? 30f;
        bool loop  = pfx?["loop"]?.Value<bool>() ?? false;
        float fw   = pfx?["frameSize"]?[0]?.Value<float>() ?? framesArr[0]["frame"]["w"].Value<float>();
        float fh   = pfx?["frameSize"]?[1]?.Value<float>() ?? framesArr[0]["frame"]["h"].Value<float>();
        float pivX = pfx?["pivot"]?[0]?.Value<float>() ?? (fw * 0.5f);
        float pivY = pfx?["pivot"]?[1]?.Value<float>() ?? (fh * 0.5f);

        // Convert top-left pivot from pixelfx to Unity bottom-left normalized pivot
        Vector2 unityPivot = new Vector2(
            fw > 0f ? Mathf.Clamp01(pivX / fw) : 0.5f,
            fh > 0f ? Mathf.Clamp01(1f - (pivY / fh)) : 0.5f);

        // 1. Configure TextureImporter & slice frames via modern ISpriteEditorDataProvider
        var importer = AssetImporter.GetAtPath(pngAssetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[PixelFxImporter] TextureImporter not found for: " + pngAssetPath);
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(texW, texH)));
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        var rects = new List<SpriteRect>(framesArr.Count);
        for (int i = 0; i < framesArr.Count; i++)
        {
            var f = framesArr[i]["frame"];
            int fx = f["x"].Value<int>();
            int fy = f["y"].Value<int>();
            int w  = f["w"].Value<int>();
            int h  = f["h"].Value<int>();

            int unityY = texH - fy - h;
            rects.Add(new SpriteRect
            {
                name = $"{baseName}_{i:D3}",
                spriteID = GUID.Generate(),
                rect = new Rect(fx, unityY, w, h),
                alignment = SpriteAlignment.Custom,
                pivot = unityPivot
            });
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        dataProvider.Apply();
        importer.SaveAndReimport();

        // 2. Load sliced sprites in exact frame order
        var sprites = AssetDatabase.LoadAllAssetsAtPath(pngAssetPath)
            .OfType<Sprite>()
            .OrderBy(s => s.name, StringComparer.Ordinal)
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogError("[PixelFxImporter] Failed to load sliced sprites from: " + pngAssetPath);
            return null;
        }

        // 3. Create AnimationClip
        EnsureFolder(AnimsOutDir);
        string clipPath = $"{AnimsOutDir}/{baseName}.anim";
        var clip = new AnimationClip { frameRate = fps };

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[sprites.Length];
        float frameStep = 1f / Mathf.Max(1f, fps);
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i * frameStep,
                value = sprites[i]
            };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

        CreateOrReplaceAsset(clip, clipPath);
        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

        // 4. Create AnimatorController
        string ctrlPath = $"{AnimsOutDir}/{baseName}.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);
        var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);

        // 5. Create ready-to-drop VFX Prefab
        EnsureFolder(PrefabsOutDir);
        string prefabPath = $"{PrefabsOutDir}/{baseName}.prefab";

        var tempGo = new GameObject(baseName);
        var sr = tempGo.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[0];
        sr.sortingOrder = sortingOrder;

        var animator = tempGo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        if (!loop)
        {
            var oneShot = tempGo.AddComponent<PixelFxOneShot>();
            oneShot.Configure(sprites.Length * frameStep + 0.05f, true);
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
        UnityEngine.Object.DestroyImmediate(tempGo);

        AssetDatabase.SaveAssets();
        Debug.Log($"[PixelFxImporter] Imported '{baseName}' ({sprites.Length} frames @ {fps}fps, loop={loop}) -> {prefabPath}");
        return prefab;
    }

    private static void CreateOrReplaceAsset<T>(T asset, string assetPath) where T : UnityEngine.Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(assetPath) != null)
            AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(asset, assetPath);
    }

    private static void EnsureFolder(string assetFolder)
    {
        if (AssetDatabase.IsValidFolder(assetFolder)) return;
        string[] parts = assetFolder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static string SanitizeAssetName(string raw)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            raw = raw.Replace(c, '_');
        return raw.Replace(' ', '_').Replace('-', '_');
    }
}

/// <summary>
/// Simple EditorWindow (QUESTY > PixelFX > Importer Window) for browsing/exporting any pixelfx effect into Unity.
/// </summary>
public class PixelFxImporterWindow : EditorWindow
{
    private string effectId = "fire/campfire";
    private string optsJson = "";
    private string customName = "";
    private float ppu = 32f;
    private int sortingOrder = 10;

    [MenuItem("QUESTY/PixelFX/Importer Window...")]
    public static void ShowWindow()
    {
        var win = GetWindow<PixelFxImporterWindow>("PixelFX Importer");
        win.minSize = new Vector2(380, 210);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Patch.gg PixelFX -> Unity Importer", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Exports any of the 244 effects in .tools/pixelfx directly into a sliced Sprite sheet, AnimationClip, AnimatorController, and VFX Prefab.",
            MessageType.Info);

        effectId     = EditorGUILayout.TextField("Effect ID", effectId);
        optsJson     = EditorGUILayout.TextField("Options JSON (optional)", optsJson);
        customName   = EditorGUILayout.TextField("Custom Name (optional)", customName);
        ppu          = EditorGUILayout.FloatField("Pixels Per Unit", ppu);
        sortingOrder = EditorGUILayout.IntField("Sorting Order", sortingOrder);

        GUILayout.Space(8);
        if (GUILayout.Button("Export & Import to Unity", GUILayout.Height(30)))
        {
            var prefab = PixelFxImporter.ExportAndImport(effectId, optsJson, ppu, sortingOrder, customName);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }
    }
}
