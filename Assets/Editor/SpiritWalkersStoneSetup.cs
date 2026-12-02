using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Creates the Mythical weapon "Spirit Walker's Stone":
/// - Configures icon & 4 Spirit Guard back-avatar sprites (Point filter, Uncompressed)
/// - Creates Assets/Scriptable Objects/SpiritWalkersStone.asset (WeaponInfo)
/// - Creates Assets/Prefabs/Weapons/SpiritWalkersStone.prefab
/// - Adds Spirit Walker's Stone (Mythical grade) into InventoryUI in UICanvas.prefab
/// </summary>
public static class SpiritWalkersStoneSetup
{
    private const string IconPath        = "Assets/Resources/SpiritWalker/SpiritWalkersStone_Icon.png";
    private const string TigerPath       = "Assets/Resources/SpiritWalker/SpiritBack_Tiger.png";
    private const string TurtlePath      = "Assets/Resources/SpiritWalker/SpiritBack_Turtle.png";
    private const string BearPath        = "Assets/Resources/SpiritWalker/SpiritBack_Bear.png";
    private const string PhoenixPath     = "Assets/Resources/SpiritWalker/SpiritBack_Phoenix.png";
    private const string WeaponInfoPath  = "Assets/Scriptable Objects/SpiritWalkersStone.asset";
    private const string PrefabPath      = "Assets/Prefabs/Weapons/SpiritWalkersStone.prefab";
    private const string UICanvasPath    = "Assets/Prefabs/Scene Management/UICanvas.prefab";

    [MenuItem("QUESTY/Create & Equip Spirit Walker's Stone")]
    public static void Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // 1. Configure pixel-art import settings
        ConfigureSprite(IconPath,    48f, new Vector2(0.5f, 0.5f));
        ConfigureSprite(TigerPath,   64f, new Vector2(0.5f, 0.15f));
        ConfigureSprite(TurtlePath,  64f, new Vector2(0.5f, 0.15f));
        ConfigureSprite(BearPath,    64f, new Vector2(0.5f, 0.15f));
        ConfigureSprite(PhoenixPath, 64f, new Vector2(0.5f, 0.15f));
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        var iconSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
        var tigerSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(TigerPath);
        var turtleSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(TurtlePath);
        var bearSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(BearPath);
        var phoenixSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PhoenixPath);

        // 2. Build unarmed Spirit Martial Arts AnimatorOverrideController (Tiger, Turtle, Bear, Phoenix!)
        var overrideCtrl = BuildSpiritAnimatorOverride();

        // 3. Create or update WeaponInfo ScriptableObject
        var info = AssetDatabase.LoadAssetAtPath<WeaponInfo>(WeaponInfoPath);
        if (info == null)
        {
            info = ScriptableObject.CreateInstance<WeaponInfo>();
            AssetDatabase.CreateAsset(info, WeaponInfoPath);
        }
        info.weaponDamage = 55;
        info.weaponCooldown = 0.25f;
        info.weaponRange = 2.6f;

        // 4. Create SpiritWalkersStone weapon prefab with custom unarmed AnimatorOverrideController
        var tempGo = new GameObject("SpiritWalkersStone");
        var sws = tempGo.AddComponent<SpiritWalkersStone>();
        var so = new SerializedObject(sws);
        so.FindProperty("weaponInfo").objectReferenceValue = info;
        so.FindProperty("playerAnimatorOverride").objectReferenceValue = overrideCtrl;
        so.FindProperty("tigerSpiritSprite").objectReferenceValue = tigerSpr;
        so.FindProperty("turtleSpiritSprite").objectReferenceValue = turtleSpr;
        so.FindProperty("bearSpiritSprite").objectReferenceValue = bearSpr;
        so.FindProperty("phoenixSpiritSprite").objectReferenceValue = phoenixSpr;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(tempGo, PrefabPath);
        Object.DestroyImmediate(tempGo);

        info.weaponPrefab = prefab;
        EditorUtility.SetDirty(info);

        // 5. Add to InventoryUI inside UICanvas.prefab (Mythical grade!)
        AddWeaponToUICanvasPrefab(info, iconSpr);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SpiritWalkersStoneSetup] Built unarmed Spirit Martial Arts AnimatorOverrideController + wired Spirit Walker's Stone!");
    }

    private static AnimatorOverrideController BuildSpiritAnimatorOverride()
    {
        const string baseCtrlPath = "Assets/Animations/Player/Player.controller";
        const string overridePath = "Assets/Animations/Player/Player_SpiritWalker.overrideController";
        const string clipDir      = "Assets/Animations/Player/SpiritWalker";

        if (!AssetDatabase.IsValidFolder(clipDir))
            AssetDatabase.CreateFolder("Assets/Animations/Player", "SpiritWalker");

        var baseCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(baseCtrlPath);
        if (baseCtrl == null)
        {
            Debug.LogError("[SpiritWalkersStoneSetup] Missing base controller at " + baseCtrlPath);
            return null;
        }

        // Slice all 4 bespoke Spirit Guard martial-arts sheets (4 frames x 256x256 @ PPU 64)
        // Readable cinematic martial-arts frame rates so every hand-drawn spirit pose shines!
        var clips = new Dictionary<string, AnimationClip>();
        var stanceFps = new (string name, float fps)[]
        {
            ("Tiger",   10.5f),
            ("Turtle",   8.5f),
            ("Bear",     8.0f),
            ("Phoenix",  8.5f)
        };

        foreach (var (stance, fps) in stanceFps)
        {
            string sheetPath = $"Assets/Sprites/Player/SpiritWalker/Spirit_{stance}_Custom.png";
            var sprites = Slice4FrameSheet(sheetPath, $"Spirit_{stance}_");
            string clipPath = $"{clipDir}/Spirit_{stance}.anim";
            var clip = CreateSpriteClip(clipPath, sprites, fps);
            clips[stance] = clip;
        }

        // Create or update AnimatorOverrideController
        var overrideCtrl = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
        if (overrideCtrl == null)
        {
            overrideCtrl = new AnimatorOverrideController(baseCtrl);
            AssetDatabase.CreateAsset(overrideCtrl, overridePath);
        }
        else
        {
            overrideCtrl.runtimeAnimatorController = baseCtrl;
        }

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        overrideCtrl.GetOverrides(overrides);

        for (int i = 0; i < overrides.Count; i++)
        {
            var orig = overrides[i].Key;
            if (orig == null) continue;
            string n = orig.name;

            AnimationClip replacement = n switch
            {
                "Attack" or "Attack1_Down" or "Attack1_Up"  => clips["Tiger"],
                "Attack2" or "Attack2_Down" or "Attack2_Up" => clips["Turtle"],
                "Attack3" or "Attack3_Down" or "Attack3_Up" => clips["Bear"],
                "Attack4" or "Attack4_Down" or "Attack4_Up" => clips["Phoenix"],
                "Attack5" or "Attack5_Down" or "Attack5_Up" => clips["Phoenix"],
                _ => null
            };

            if (replacement != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(orig, replacement);
            }
        }

        overrideCtrl.ApplyOverrides(overrides);
        EditorUtility.SetDirty(overrideCtrl);
        return overrideCtrl;
    }

    private static Sprite[] Slice4FrameSheet(string assetPath, string prefix)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return Array.Empty<Sprite>();

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 64f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        var rects = new SpriteRect[4];
        for (int i = 0; i < 4; i++)
        {
            rects[i] = new SpriteRect
            {
                name = $"{prefix}{i}",
                spriteID = GUID.Generate(),
                rect = new Rect(i * 256, 0, 256, 256),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }
        dp.SetSpriteRects(rects);
        dp.Apply();
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .OrderBy(s => s.name, StringComparer.Ordinal)
            .ToArray();
    }

    private static AnimationClip CreateSpriteClip(string clipPath, Sprite[] sprites, float fps)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            AssetDatabase.DeleteAsset(clipPath);

        var clip = new AnimationClip { frameRate = fps };
        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[sprites.Length];
        float dt = 1f / Mathf.Max(1f, fps);
        for (int i = 0; i < sprites.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = i * dt, value = sprites[i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, clipPath);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
    }

    private static void AddWeaponToUICanvasPrefab(WeaponInfo info, Sprite iconSpr)
    {
        if (!File.Exists(Path.GetFullPath(UICanvasPath)))
        {
            Debug.LogWarning("[SpiritWalkersStoneSetup] UICanvas.prefab not found at " + UICanvasPath);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(UICanvasPath);
        try
        {
            var invUi = root.GetComponentInChildren<InventoryUI>(true);
            if (invUi == null)
            {
                Debug.LogWarning("[SpiritWalkersStoneSetup] InventoryUI component not found inside UICanvas.prefab");
                return;
            }

            var invSo = new SerializedObject(invUi);
            var slotsProp = invSo.FindProperty("slots");
            if (slotsProp == null || !slotsProp.isArray)
            {
                Debug.LogWarning("[SpiritWalkersStoneSetup] InventoryUI.slots property not found.");
                return;
            }

            int targetIdx = -1;
            // Check if already present
            for (int i = 0; i < slotsProp.arraySize; i++)
            {
                var elem = slotsProp.GetArrayElementAtIndex(i);
                var wi = elem.FindPropertyRelative("weaponInfo").objectReferenceValue as WeaponInfo;
                if (wi == info || (wi != null && wi.name == "SpiritWalkersStone"))
                {
                    targetIdx = i;
                    break;
                }
            }
            // Otherwise find first empty slot
            if (targetIdx < 0)
            {
                for (int i = 0; i < slotsProp.arraySize; i++)
                {
                    var elem = slotsProp.GetArrayElementAtIndex(i);
                    if (elem.FindPropertyRelative("weaponInfo").objectReferenceValue == null)
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }
            if (targetIdx < 0)
            {
                targetIdx = slotsProp.arraySize;
                slotsProp.InsertArrayElementAtIndex(targetIdx);
            }

            var slot = slotsProp.GetArrayElementAtIndex(targetIdx);
            slot.FindPropertyRelative("displayName").stringValue = "Spirit Walker's Stone";
            slot.FindPropertyRelative("rarityLabel").stringValue = "Mythical";
            slot.FindPropertyRelative("rarityColor").colorValue = new Color(1.0f, 0.28f, 0.42f, 1.0f);
            slot.FindPropertyRelative("salvageValue").intValue = 500;
            slot.FindPropertyRelative("weaponInfo").objectReferenceValue = info;
            slot.FindPropertyRelative("icon").objectReferenceValue = iconSpr;
            invSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, UICanvasPath);
            Debug.Log($"[SpiritWalkersStoneSetup] Added 'Spirit Walker's Stone' (Mythical) to Inventory slot #{targetIdx + 1} in UICanvas.prefab!");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureSprite(string assetPath, float ppu, Vector2 pivot)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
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
}
