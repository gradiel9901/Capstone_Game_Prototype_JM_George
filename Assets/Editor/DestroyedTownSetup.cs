using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class DestroyedTownSetup
{
    private const string CobbleRuleSheetPath = "Assets/Sprites/DestroyedTown/TownCobble_RuleSheet.png";
    private const string CobbleRuleTilePath  = "Assets/Materials/Tilemap/Rules/CobbleRoadRuleTile.asset";
    private const string DirtRuleSheetPath   = "Assets/Sprites/DestroyedTown/TownDirt_RuleSheet.png";
    private const string DirtRuleTilePath    = "Assets/Materials/Tilemap/Rules/DirtClearingRuleTile.asset";
    private const string AutumnTreeSrcPng    = "Assets/Sprites/Vegetation/Tree .png";
    private const string AutumnTreeOutPng    = "Assets/Sprites/DestroyedTown/AutumnRuinTree.png";
    private const string RuinTreeSrcPrefab   = "Assets/Prefabs/Vegetations/Ruin Tree.prefab";
    private const string AutumnTreeOutPrefab = "Assets/Prefabs/Vegetations/Autumn Ruin Tree.prefab";
    private const string HousesPath          = "Assets/Sprites/DestroyedTown/DestroyedHouses_Sheet.png";
    private const string RubblePath          = "Assets/Sprites/DestroyedTown/DestroyedRubble_Sheet.png";
    private const string PropsSheetDir       = "Assets/Sprites/DestroyedTown/Props";

    private const string TileAssetsDir = "Assets/Materials/Tilemap/Tiles/DestroyedTown";
    private const string PaletteDir    = "Assets/Materials/Tilemap/Palettes";
    private const string Place1Scene   = "Assets/Scenes/Place 1.unity";
    private const string TutorialScene = "Assets/Scenes/Tutorial.unity";

    public static void Run()
    {
        EnsureDir("Assets/Sprites/DestroyedTown");
        EnsureDir(PropsSheetDir);
        EnsureDir(TileAssetsDir);
        EnsureDir(PaletteDir);
        EnsureDir("Assets/Materials/Tilemap/Rules");

        // Remove noisy black scorch tile artifacts and old unused assets
        DeleteAssetIfExists("Assets/Sprites/DestroyedTown/TownScorch_RuleSheet.png");
        DeleteAssetIfExists("Assets/Materials/Tilemap/Rules/ScorchedAshRuleTile.asset");
        DeleteAssetIfExists("Assets/Sprites/DestroyedTown/ForestTown_GroundTileset.png");
        DeleteAssetIfExists("Assets/Sprites/DestroyedTown/TownCobble_16x16.png");
        DeleteAssetIfExists($"{PropsSheetDir}/TownProp_TreeLarge.png");
        DeleteAssetIfExists($"{PropsSheetDir}/TownProp_TreeMedium.png");
        DeleteAssetIfExists($"{PropsSheetDir}/TownProp_Bush.png");

        // 1. Generate seamless 16-neighbor Cobblestone & Dirt RuleTile sheets + town structures & Autumn Ruin Tree
        GenerateCobbleRuleSheet16x16();
        GenerateDirtRuleSheet16x16();
        var customProps = GenerateStyledVillageProps();
        var autumnTreePrefab = CreateAutumnRuinTreePrefab();

        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // 2. Slice sprites cleanly
        var cobbleSprites = SliceRuleSheet(CobbleRuleSheetPath, "CobbleMask_");
        var dirtSprites   = SliceRuleSheet(DirtRuleSheetPath, "DirtMask_");
        SliceHouses();
        SliceRubble();

        // 3. Create true Unity RuleTiles + Tile Palette
        var cobbleRuleTile = CreateCardinalRuleTile(CobbleRuleTilePath, cobbleSprites);
        var dirtRuleTile   = CreateCardinalRuleTile(DirtRuleTilePath, dirtSprites);
        CreateTilePalette(cobbleRuleTile, dirtRuleTile);

        // 4. Build dense destroyed town Place 1 scene
        CreatePlace1Scene(cobbleRuleTile, dirtRuleTile, customProps, autumnTreePrefab);

        // 5. Update Build Settings
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[DestroyedTownSetup] Built Place 1 with town buildings, market/smithy, dead NPCs, and clean RuleTiles!");
    }

    private struct StyledProps
    {
        public Sprite watchtower;
        public Sprite stoneWell;
        public Sprite tent;
        public Sprite campfire;
        public Sprite fallenLogs;
        public Sprite stoneWallH;
        public Sprite marketStall;
        public Sprite brokenCart;
        public Sprite blacksmith;
        public Sprite streetLamp;
        public Sprite deadGuard;
        public Sprite deadArcher;
        public Sprite deadVillager;
    }

    private static void EnsureDir(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
            Directory.CreateDirectory(Path.GetFullPath(path));
    }

    private static void DeleteAssetIfExists(string path)
    {
        if (File.Exists(Path.GetFullPath(path)))
            AssetDatabase.DeleteAsset(path);
    }

    private static void ConfigureImporter(TextureImporter importer, int ppu)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = ppu;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }

    private static void ApplySpriteRects(string assetPath, SpriteRect[] rects)
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var importer = AssetImporter.GetAtPath(assetPath);
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null) return;

        dataProvider.InitSpriteEditorDataProvider();
        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        if (dataProvider.targetObject is AssetImporter ai) ai.SaveAndReimport();
    }

    // 16-cell 4x4 Seamless Cobblestone RuleTile Sheet (64x64, 16x16 per tile @ 16 PPU, transparent edges)
    // Cell index = 4-bit cardinal neighbor mask: bit0=N(1), bit1=E(2), bit2=S(4), bit3=W(8)
    private static void GenerateCobbleRuleSheet16x16()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.SetPixels32(new Color32[64 * 64]);

        Color32 outline   = new Color32(34, 48, 42, 215);
        Color32 stoneGap  = new Color32(48, 66, 56, 255);
        Color32 stoneDark = new Color32(76, 94, 88, 255);
        Color32 stoneMid  = new Color32(106, 124, 118, 255);
        Color32 stoneLit  = new Color32(134, 152, 144, 255);

        for (int mask = 0; mask < 16; mask++)
        {
            bool hasN = (mask & 1) != 0;
            bool hasE = (mask & 2) != 0;
            bool hasS = (mask & 4) != 0;
            bool hasW = (mask & 8) != 0;

            int col = mask % 4;
            int row = mask / 4;
            int x0 = col * 16;
            int y0 = (3 - row) * 16;

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    // Organic inset distance from any missing cardinal border
                    int dN = hasN ? 99 : (15 - y);
                    int dS = hasS ? 99 : y;
                    int dE = hasE ? 99 : (15 - x);
                    int dW = hasW ? 99 : x;
                    int minEdge = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));

                    // Wavy pebble-like outer border so road edges curve naturally over grass
                    int jitter = ((x * 37 + y * 53) % 3 == 0) ? 1 : 0;
                    if (minEdge < 1 + jitter)
                    {
                        // Soft outline pixel at boundary of stones
                        if (minEdge == jitter && ((x + y) % 2 == 0))
                            tex.SetPixel(x0 + x, y0 + y, outline);
                        continue; // Transparent -> shows underlying grass/dirt seamlessly!
                    }

                    // Seamless continuous stone pattern wrapping cleanly modulo 16 across neighboring cells
                    int br = y / 4;
                    int bx = (x + (br % 2) * 4) % 8;
                    int by = y % 4;
                    bool mortar = (bx == 0 || by == 0);
                    int h = ((x * 73856093) ^ (y * 19349663)) & 0xFF;

                    Color32 c;
                    if (minEdge == 1 + jitter)
                    {
                        c = stoneDark;
                    }
                    else if (mortar)
                    {
                        c = stoneGap;
                    }
                    else if (bx == 1 || by == 3)
                    {
                        c = stoneLit;
                    }
                    else
                    {
                        c = (h < 70) ? stoneDark : stoneMid;
                    }

                    tex.SetPixel(x0 + x, y0 + y, c);
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(CobbleRuleSheetPath), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static StyledProps GenerateStyledVillageProps()
    {
        var props = new StyledProps();
        props.watchtower   = CreatePropSprite("TownProp_Watchtower.png", 44, 68, 16, new Vector2(0.5f, 0.12f), DrawWatchtower16);
        props.stoneWell    = CreatePropSprite("TownProp_StoneWell.png", 32, 34, 16, new Vector2(0.5f, 0.22f), DrawStoneWell16);
        props.tent         = CreatePropSprite("TownProp_Tent.png", 40, 34, 16, new Vector2(0.5f, 0.18f), DrawTent16);
        props.campfire     = CreatePropSprite("TownProp_Campfire.png", 22, 22, 16, new Vector2(0.5f, 0.35f), DrawCampfire16);
        props.fallenLogs   = CreatePropSprite("TownProp_FallenLogs.png", 34, 22, 16, new Vector2(0.5f, 0.35f), DrawFallenLogs16);
        props.stoneWallH   = CreatePropSprite("TownProp_StoneWallH.png", 38, 24, 16, new Vector2(0.5f, 0.20f), DrawStoneWall16);
        props.marketStall  = CreatePropSprite("TownProp_MarketStall.png", 48, 42, 16, new Vector2(0.5f, 0.15f), DrawMarketStall16);
        props.brokenCart   = CreatePropSprite("TownProp_BrokenCart.png", 44, 32, 16, new Vector2(0.5f, 0.25f), DrawBrokenCart16);
        props.blacksmith   = CreatePropSprite("TownProp_Blacksmith.png", 46, 36, 16, new Vector2(0.5f, 0.20f), DrawBlacksmithForge16);
        props.streetLamp   = CreatePropSprite("TownProp_StreetLamp.png", 18, 42, 16, new Vector2(0.5f, 0.10f), DrawStreetLamp16);
        props.deadGuard    = CreatePropSprite("TownProp_DeadGuard.png", 36, 26, 24, new Vector2(0.5f, 0.40f), t => DrawDeadNpc(t, 0));
        props.deadArcher   = CreatePropSprite("TownProp_DeadArcher.png", 36, 26, 24, new Vector2(0.5f, 0.40f), t => DrawDeadNpc(t, 1));
        props.deadVillager = CreatePropSprite("TownProp_DeadVillager.png", 36, 26, 24, new Vector2(0.5f, 0.40f), t => DrawDeadNpc(t, 2));
        return props;
    }

    private static GameObject CreateAutumnRuinTreePrefab()
    {
        if (!File.Exists(Path.GetFullPath(AutumnTreeSrcPng)) || !File.Exists(Path.GetFullPath(RuinTreeSrcPrefab)))
            return null;

        byte[] raw = File.ReadAllBytes(Path.GetFullPath(AutumnTreeSrcPng));
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(tex, raw);
        Color32[] pixels = tex.GetPixels32();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (c.a < 10) continue;

            // Keep warm brown bark/trunk untouched (r noticeably higher than g and b)
            bool isBark = c.r > c.g + 12 && c.r > c.b + 14;
            if (isBark) continue;

            // Recolor slate-teal/green foliage into rich dithered Autumn orange/amber/gold
            float lum = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
            float t = Mathf.Clamp01((lum - 0.16f) / 0.34f);

            Color32 shadow = new Color32(82, 28, 22, c.a);    // deep russet shadow
            Color32 mid    = new Color32(174, 72, 28, c.a);   // warm burnt orange
            Color32 lit    = new Color32(228, 142, 46, c.a);  // golden amber leaf clusters

            Color32 outCol = t < 0.5f
                ? Color32.Lerp(shadow, mid, t * 2f)
                : Color32.Lerp(mid, lit, (t - 0.5f) * 2f);
            pixels[i] = outCol;
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(AutumnTreeOutPng), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(AutumnTreeOutPng, ImportAssetOptions.ForceUpdate);
        var srcImp = AssetImporter.GetAtPath(AutumnTreeSrcPng) as TextureImporter;
        var outImp = (TextureImporter)AssetImporter.GetAtPath(AutumnTreeOutPng);
        outImp.textureType = TextureImporterType.Sprite;
        outImp.spriteImportMode = SpriteImportMode.Single;
        outImp.filterMode = FilterMode.Point;
        outImp.textureCompression = TextureImporterCompression.Uncompressed;
        outImp.spritePixelsPerUnit = srcImp != null ? srcImp.spritePixelsPerUnit : 16f;
        if (srcImp != null)
        {
            var settings = new TextureImporterSettings();
            srcImp.ReadTextureSettings(settings);
            outImp.SetTextureSettings(settings);
        }
        outImp.SaveAndReimport();

        var autumnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(AutumnTreeOutPng);

        if (File.Exists(Path.GetFullPath(AutumnTreeOutPrefab)))
            AssetDatabase.DeleteAsset(AutumnTreeOutPrefab);
        AssetDatabase.CopyAsset(RuinTreeSrcPrefab, AutumnTreeOutPrefab);
        AssetDatabase.Refresh();

        var pfRoot = PrefabUtility.LoadPrefabContents(AutumnTreeOutPrefab);
        if (pfRoot != null)
        {
            var sr = pfRoot.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && autumnSprite != null) sr.sprite = autumnSprite;
            PrefabUtility.SaveAsPrefabAsset(pfRoot, AutumnTreeOutPrefab);
            PrefabUtility.UnloadPrefabContents(pfRoot);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(AutumnTreeOutPrefab);
    }

    private static Sprite CreatePropSprite(string fileName, int w, int h, int ppu, Vector2 pivot, Action<Texture2D> draw)
    {
        string path = $"{PropsSheetDir}/{fileName}";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(new Color32[w * h]);
        draw(tex);
        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spritePixelsPerUnit = ppu;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // --- 16-PPU Dithered Pixel Art Props Matching Project Artstyle ---
    private static void DrawWatchtower16(Texture2D tex)
    {
        Color32 outline  = new Color32(26, 30, 32, 255);
        Color32 woodDark = new Color32(82, 46, 34, 255);
        Color32 woodMid  = new Color32(118, 72, 48, 255);
        Color32 thatch   = new Color32(142, 114, 72, 255);
        Color32 moss     = new Color32(62, 108, 80, 255);

        FillEllipse(tex, 22, 6, 14, 4, new Color32(28, 38, 42, 110));
        DrawLine(tex, 12, 6, 14, 44, outline, 3);
        DrawLine(tex, 32, 6, 30, 44, outline, 3);
        DrawLine(tex, 12, 6, 14, 44, woodDark, 2);
        DrawLine(tex, 32, 6, 30, 44, woodDark, 2);
        DrawLine(tex, 13, 14, 31, 28, woodMid, 1);
        DrawLine(tex, 31, 14, 13, 28, woodMid, 1);
        FillRect(tex, 10, 36, 24, 7, outline);
        FillRect(tex, 11, 37, 22, 5, woodMid);
        DrawLine(tex, 12, 42, 12, 56, woodDark, 2);
        DrawLine(tex, 32, 42, 32, 56, woodDark, 2);
        for (int y = 0; y < 13; y++)
        {
            int hw = 14 - y;
            FillRect(tex, 22 - hw, 54 + y, hw * 2, 1, ((y + hw) % 2 == 0) ? thatch : woodDark);
        }
        FillDisc(tex, 17, 56, 2, moss);
        FillDisc(tex, 27, 58, 2, moss);
    }

    private static void DrawStoneWell16(Texture2D tex)
    {
        Color32 outline   = new Color32(26, 32, 34, 255);
        Color32 stoneDark = new Color32(64, 78, 78, 255);
        Color32 stoneMid  = new Color32(106, 124, 120, 255);
        Color32 stoneLit  = new Color32(138, 156, 148, 255);
        Color32 water     = new Color32(36, 72, 86, 255);
        Color32 wood      = new Color32(102, 62, 42, 255);
        Color32 moss      = new Color32(68, 120, 84, 255);

        FillEllipse(tex, 16, 7, 11, 5, new Color32(28, 38, 42, 105));
        FillEllipse(tex, 16, 11, 10, 7, outline);
        FillEllipse(tex, 16, 11, 9, 6, stoneDark);
        FillEllipse(tex, 16, 14, 9, 6, stoneMid);
        FillEllipse(tex, 16, 14, 6, 3, water);
        FillDisc(tex, 10, 12, 2, moss);
        FillDisc(tex, 22, 10, 2, stoneLit);
        DrawLine(tex, 10, 14, 10, 27, wood, 2);
        DrawLine(tex, 22, 14, 22, 27, wood, 2);
        DrawLine(tex, 9, 27, 23, 27, wood, 2);
    }

    private static void DrawTent16(Texture2D tex)
    {
        Color32 outline = new Color32(28, 32, 32, 255);
        Color32 dark    = new Color32(104, 98, 84, 255);
        Color32 lit     = new Color32(142, 134, 114, 255);
        Color32 inside  = new Color32(38, 36, 34, 255);

        FillEllipse(tex, 20, 6, 15, 4, new Color32(28, 38, 42, 100));
        for (int y = 0; y < 20; y++)
        {
            int hw = Mathf.RoundToInt(16 * (1f - y / 22f));
            FillRect(tex, 20 - hw - 1, 6 + y, (hw + 1) * 2, 1, outline);
            FillRect(tex, 20 - hw, 6 + y, hw * 2, 1, (y > 10 || (y % 2 == 0 && hw > 4)) ? lit : dark);
        }
        for (int y = 0; y < 10; y++)
        {
            int hw = Mathf.Max(1, 5 - y / 2);
            FillRect(tex, 20 - hw, 6 + y, hw * 2, 1, inside);
        }
    }

    private static void DrawCampfire16(Texture2D tex)
    {
        Color32 stone    = new Color32(98, 114, 110, 255);
        Color32 wood     = new Color32(84, 48, 32, 255);
        Color32 flameOut = new Color32(238, 104, 34, 255);
        Color32 flameIn  = new Color32(252, 218, 92, 255);

        FillEllipse(tex, 11, 8, 7, 5, new Color32(46, 38, 30, 190));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            FillDisc(tex, 11 + Mathf.RoundToInt(Mathf.Cos(a) * 6f), 8 + Mathf.RoundToInt(Mathf.Sin(a) * 4f), 2, stone);
        }
        DrawLine(tex, 7, 7, 15, 11, wood, 2);
        DrawLine(tex, 15, 7, 7, 11, wood, 2);
        FillDisc(tex, 11, 11, 3, flameOut);
        FillDisc(tex, 11, 12, 2, flameIn);
    }

    private static void DrawFallenLogs16(Texture2D tex)
    {
        Color32 outline = new Color32(28, 30, 30, 255);
        Color32 bark    = new Color32(94, 54, 36, 255);
        Color32 cut     = new Color32(168, 128, 86, 255);
        DrawLine(tex, 5, 8, 21, 14, outline, 5);
        DrawLine(tex, 5, 8, 21, 14, bark, 3);
        FillDisc(tex, 21, 14, 2, cut);
        DrawLine(tex, 15, 6, 29, 10, outline, 4);
        DrawLine(tex, 15, 6, 29, 10, bark, 2);
        FillDisc(tex, 29, 10, 1, cut);
    }

    private static void DrawMarketStall16(Texture2D tex)
    {
        Color32 outline = new Color32(26, 24, 24, 255);
        Color32 wood    = new Color32(106, 68, 42, 255);
        Color32 dark    = new Color32(72, 44, 28, 255);
        Color32 clothR  = new Color32(158, 52, 46, 255);
        Color32 clothW  = new Color32(198, 182, 152, 255);

        FillEllipse(tex, 24, 6, 20, 4, new Color32(24, 30, 32, 105));
        // Wooden counter & posts
        FillRect(tex, 5, 7, 38, 10, outline);
        FillRect(tex, 6, 8, 36, 8, wood);
        FillRect(tex, 6, 8, 36, 3, dark);
        DrawLine(tex, 8, 15, 8, 31, outline, 3);
        DrawLine(tex, 40, 15, 40, 29, outline, 3);
        DrawLine(tex, 8, 15, 8, 31, wood, 1);
        DrawLine(tex, 40, 15, 40, 29, wood, 1);
        // Torn striped market awning
        for (int x = 4; x < 44; x++)
        {
            int h = (x > 26 && x < 34) ? 5 : 9; // Ripped gap in awning
            Color32 stripe = ((x / 5) % 2 == 0) ? clothR : clothW;
            FillRect(tex, x, 30 - h / 2, 1, h, stripe);
        }
        DrawLine(tex, 4, 34, 44, 33, outline, 2);
    }

    private static void DrawBrokenCart16(Texture2D tex)
    {
        Color32 outline = new Color32(26, 24, 22, 255);
        Color32 wood    = new Color32(108, 70, 44, 255);
        Color32 dark    = new Color32(70, 44, 28, 255);
        FillEllipse(tex, 22, 7, 17, 5, new Color32(24, 30, 32, 105));
        // Tilted wagon bed & broken shafts
        DrawLine(tex, 4, 9, 14, 14, wood, 2);
        FillRect(tex, 12, 10, 24, 12, outline);
        FillRect(tex, 13, 11, 22, 10, wood);
        FillRect(tex, 14, 12, 20, 4, dark);
        // Wagon wheel
        FillDisc(tex, 22, 10, 6, outline);
        FillDisc(tex, 22, 10, 5, wood);
        FillDisc(tex, 22, 10, 2, dark);
    }

    private static void DrawBlacksmithForge16(Texture2D tex)
    {
        Color32 outline = new Color32(26, 28, 30, 255);
        Color32 stone   = new Color32(94, 104, 102, 255);
        Color32 dark    = new Color32(58, 66, 68, 255);
        Color32 glow    = new Color32(240, 106, 28, 255);
        Color32 iron    = new Color32(46, 52, 58, 255);

        FillEllipse(tex, 22, 7, 18, 5, new Color32(24, 30, 32, 105));
        // Stone forge furnace
        FillRect(tex, 5, 8, 20, 22, outline);
        FillRect(tex, 6, 9, 18, 20, stone);
        FillRect(tex, 10, 26, 10, 8, dark);
        FillRect(tex, 10, 10, 10, 7, glow);
        // Iron anvil & water trough beside forge
        FillRect(tex, 28, 8, 12, 7, outline);
        FillRect(tex, 29, 9, 10, 5, iron);
        FillRect(tex, 31, 13, 8, 3, stone);
    }

    private static void DrawStreetLamp16(Texture2D tex)
    {
        Color32 iron  = new Color32(42, 48, 54, 255);
        Color32 steel = new Color32(82, 92, 98, 255);
        Color32 flame = new Color32(252, 212, 88, 255);

        FillEllipse(tex, 9, 4, 5, 2, new Color32(20, 24, 26, 105));
        FillRect(tex, 7, 4, 4, 4, iron);
        DrawLine(tex, 9, 6, 9, 34, iron, 2);
        DrawLine(tex, 9, 34, 13, 34, steel, 2);
        FillRect(tex, 10, 28, 5, 6, iron);
        FillRect(tex, 11, 29, 3, 4, flame);
    }

    // Fallen NPCs matching Warrior_Purple / Archer_Blue / Villager style
    private static void DrawDeadNpc(Texture2D tex, int kind)
    {
        Color32 outline = new Color32(24, 18, 22, 255);
        Color32 bloodD  = new Color32(108, 10, 18, 220);
        Color32 bloodB  = new Color32(168, 18, 28, 235);
        Color32 armor   = kind == 0 ? new Color32(94, 62, 122, 255) : (kind == 1 ? new Color32(46, 86, 124, 255) : new Color32(124, 92, 64, 255));
        Color32 helm    = kind == 2 ? new Color32(182, 144, 114, 255) : new Color32(218, 206, 152, 255);
        Color32 plume   = kind == 0 ? new Color32(126, 68, 154, 255) : (kind == 1 ? new Color32(58, 148, 162, 255) : new Color32(84, 56, 38, 255));

        // Crimson blood pool beneath fallen body
        FillEllipse(tex, 16, 10, 12, 6, bloodD);
        FillEllipse(tex, 14, 11, 8, 4, bloodB);

        // Fallen torso slumped horizontally
        FillEllipse(tex, 18, 12, 9, 5, outline);
        FillEllipse(tex, 18, 12, 8, 4, armor);
        // Legs trailing right
        DrawLine(tex, 24, 11, 30, 9, outline, 3);
        DrawLine(tex, 24, 13, 29, 14, outline, 3);
        // Helmet / head slumped left
        FillDisc(tex, 10, 14, 5, outline);
        FillDisc(tex, 10, 14, 4, helm);
        FillDisc(tex, 7, 16, 2, plume);
        if (kind == 0) SetPx(tex, 11, 14, outline); // Visor slit
    }

    private static void SetPx(Texture2D tex, int x, int y, Color32 c)
    {
        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height) tex.SetPixel(x, y, c);
    }

    private static void DrawStoneWall16(Texture2D tex)
    {
        Color32 outline = new Color32(26, 32, 34, 255);
        Color32 dark    = new Color32(72, 86, 84, 255);
        Color32 lit     = new Color32(124, 140, 134, 255);
        Color32 moss    = new Color32(68, 120, 84, 255);

        FillRect(tex, 1, 3, 36, 15, outline);
        FillRect(tex, 2, 4, 34, 13, dark);
        for (int bx = 2; bx < 34; bx += 8)
        {
            FillRect(tex, bx + 1, 11, 6, 5, lit);
            FillRect(tex, bx + 3, 5, 5, 5, lit);
        }
        FillDisc(tex, 9, 16, 2, moss);
        FillDisc(tex, 26, 15, 2, moss);
    }

    private static void GenerateDirtRuleSheet16x16()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.SetPixels32(new Color32[64 * 64]);

        Color32 dirtBase  = new Color32(140, 107, 80, 255);
        Color32 dirtDark  = new Color32(114, 84, 62, 255);
        Color32 dirtLit   = new Color32(158, 124, 94, 255);
        Color32 grassFringe = new Color32(50, 98, 66, 255);

        for (int mask = 0; mask < 16; mask++)
        {
            bool hasN = (mask & 1) != 0;
            bool hasE = (mask & 2) != 0;
            bool hasS = (mask & 4) != 0;
            bool hasW = (mask & 8) != 0;

            int col = mask % 4;
            int row = mask / 4;
            int x0 = col * 16;
            int y0 = (3 - row) * 16;

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int dN = hasN ? 99 : (15 - y);
                    int dS = hasS ? 99 : y;
                    int dE = hasE ? 99 : (15 - x);
                    int dW = hasW ? 99 : x;
                    int minEdge = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));

                    int tooth = ((x + y) % 2 == 0) ? 2 : 1;
                    if (minEdge < tooth) continue; // Transparent outer grass bleed

                    int h = ((x * 73856093) ^ (y * 19349663)) & 0xFF;
                    Color32 c = (minEdge == tooth)
                        ? grassFringe
                        : ((h < 50) ? dirtDark : ((h > 218) ? dirtLit : dirtBase));
                    tex.SetPixel(x0 + x, y0 + y, c);
                }
            }
        }

        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(DirtRuleSheetPath), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static Sprite[] SliceRuleSheet(string sheetPath, string prefix)
    {
        var importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
        if (importer == null) return Array.Empty<Sprite>();
        ConfigureImporter(importer, 16);
        var rects = new List<SpriteRect>();
        for (int mask = 0; mask < 16; mask++)
        {
            int col = mask % 4;
            int row = mask / 4;
            rects.Add(new SpriteRect
            {
                name = $"{prefix}{mask}",
                spriteID = GUID.Generate(),
                rect = new Rect(col * 16, (3 - row) * 16, 16, 16),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            });
        }
        ApplySpriteRects(sheetPath, rects.ToArray());
        return LoadSpritesSorted(sheetPath, prefix).ToArray();
    }

    private static void SliceHouses()
    {
        var importer = AssetImporter.GetAtPath(HousesPath) as TextureImporter;
        if (importer == null) return;
        ConfigureImporter(importer, 32);
        var specs = new (string name, int x, int y, int w, int h)[]
        {
            ("DestroyedHouse_Thatch", 8, 138, 113, 107),
            ("DestroyedHouse_BurntStone", 135, 138, 111, 107),
            ("DestroyedHouse_Shingle", 14, 16, 109, 97),
            ("DestroyedHouse_Watchhouse", 136, 10, 110, 113)
        };
        var rects = new SpriteRect[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            rects[i] = new SpriteRect
            {
                name = specs[i].name,
                spriteID = GUID.Generate(),
                rect = new Rect(specs[i].x, specs[i].y, specs[i].w, specs[i].h),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0.0f)
            };
        }
        ApplySpriteRects(HousesPath, rects);
    }

    private static void SliceRubble()
    {
        var importer = AssetImporter.GetAtPath(RubblePath) as TextureImporter;
        if (importer == null) return;
        ConfigureImporter(importer, 36);
        var specs = new (string name, int x, int y, int w, int h)[]
        {
            ("Rubble_SmallStones", 11, 145, 42, 30),
            ("Rubble_MediumStones", 71, 140, 49, 39),
            ("Rubble_BrickPile", 131, 135, 58, 50),
            ("Rubble_CharredPlanks", 196, 137, 56, 45),
            ("Rubble_BrokenWall", 0, 82, 64, 27),
            ("Rubble_CrackedPillar", 79, 67, 34, 57),
            ("Rubble_BrickCorner", 134, 67, 52, 55),
            ("Rubble_BurntBeams", 196, 71, 57, 53),
            ("Rubble_ShatteredBarrel", 11, 6, 42, 52),
            ("Rubble_BrokenWheel", 70, 6, 52, 52),
            ("Rubble_CrookedSign", 141, 6, 38, 53),
            ("Rubble_SmolderingAsh", 199, 13, 50, 29)
        };
        var rects = new SpriteRect[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            rects[i] = new SpriteRect
            {
                name = specs[i].name,
                spriteID = GUID.Generate(),
                rect = new Rect(specs[i].x, specs[i].y, specs[i].w, specs[i].h),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }
        ApplySpriteRects(RubblePath, rects);
    }

    private static RuleTile CreateCardinalRuleTile(string tilePath, Sprite[] maskSprites)
    {
        var rt = AssetDatabase.LoadAssetAtPath<RuleTile>(tilePath);
        bool isNew = rt == null;
        if (isNew) rt = ScriptableObject.CreateInstance<RuleTile>();

        rt.m_DefaultSprite = maskSprites.Length > 15 ? maskSprites[15] : (maskSprites.Length > 0 ? maskSprites[0] : null);
        rt.m_DefaultColliderType = Tile.ColliderType.None;
        rt.m_TilingRules.Clear();

        for (int mask = 15; mask >= 0; mask--)
        {
            if (mask >= maskSprites.Length) continue;
            var rule = new RuleTile.TilingRule
            {
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_ColliderType = Tile.ColliderType.None,
                m_Sprites = new[] { maskSprites[mask] },
                m_NeighborPositions = new List<Vector3Int>
                {
                    new Vector3Int(0, 1, 0),   // N
                    new Vector3Int(1, 0, 0),   // E
                    new Vector3Int(0, -1, 0),  // S
                    new Vector3Int(-1, 0, 0)   // W
                },
                m_Neighbors = new List<int>
                {
                    (mask & 1) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    (mask & 2) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    (mask & 4) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                    (mask & 8) != 0 ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis,
                }
            };
            rt.m_TilingRules.Add(rule);
        }

        if (isNew) AssetDatabase.CreateAsset(rt, tilePath);
        else EditorUtility.SetDirty(rt);
        AssetDatabase.SaveAssets();
        return rt;
    }

    private static void CreateTilePalette(RuleTile cobbleRuleTile, RuleTile dirtRuleTile)
    {
        string palettePrefabPath = $"{PaletteDir}/DestroyedTownPalette.prefab";
        if (File.Exists(palettePrefabPath)) AssetDatabase.DeleteAsset(palettePrefabPath);

        GameObject paletteGo = UnityEditor.Tilemaps.GridPaletteUtility.CreateNewPalette(
            PaletteDir, "DestroyedTownPalette", GridLayout.CellLayout.Rectangle,
            GridPalette.CellSizing.Automatic, new Vector3(1f, 1f, 0f), GridLayout.CellSwizzle.XYZ);

        if (paletteGo != null)
        {
            var tilemap = paletteGo.GetComponentInChildren<Tilemap>();
            if (tilemap != null)
            {
                if (cobbleRuleTile != null) tilemap.SetTile(Vector3Int.zero, cobbleRuleTile);
                if (dirtRuleTile != null) tilemap.SetTile(new Vector3Int(1, 0, 0), dirtRuleTile);
                EditorUtility.SetDirty(paletteGo);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static List<Sprite> LoadSpritesSorted(string assetPath, string prefix)
    {
        var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        var list = new List<Sprite>();
        foreach (var o in objs) if (o is Sprite s) list.Add(s);
        list.Sort((a, b) =>
        {
            if (int.TryParse(a.name.Replace(prefix, ""), out int ia) &&
                int.TryParse(b.name.Replace(prefix, ""), out int ib))
                return ia.CompareTo(ib);
            return string.Compare(a.name, b.name, StringComparison.Ordinal);
        });
        return list;
    }

    private static void CreatePlace1Scene(RuleTile cobbleRuleTile, RuleTile dirtRuleTile, StyledProps props, GameObject autumnTreePrefab)
    {
        if (File.Exists(Place1Scene)) AssetDatabase.DeleteAsset(Place1Scene);
        AssetDatabase.CopyAsset(TutorialScene, Place1Scene);
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(Place1Scene, OpenSceneMode.Single);

        var nativeGrass = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Materials/Tilemap/Tiles/grass.asset");
        var decorTiles = new List<TileBase>();
        for (int i = 0; i < 4; i++)
        {
            var dt = AssetDatabase.LoadAssetAtPath<TileBase>($"Assets/Materials/Tilemap/Tiles/decor_16x16_{i}.asset");
            if (dt != null) decorTiles.Add(dt);
        }

        string[] toDelete = { "Tileset", "Torche", "Elf", "Warrior", "Portal Block", "Dummy", "Chicken", "AreaExit (1)" };
        foreach (var name in toDelete)
        {
            var go = GameObject.Find(name);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        var gridGo = GameObject.Find("Grid");
        Tilemap groundTilemap = null;
        Tilemap wallTilemap = null;
        Tilemap dirtTilemap = null;
        Tilemap roadTilemap = null;
        Material litMat = null;

        if (gridGo != null)
        {
            gridGo.transform.position = Vector3.zero;
            var grassTf = gridGo.transform.Find("Grass");
            if (grassTf != null)
            {
                grassTf.name = "DestroyedGround";
                grassTf.localPosition = Vector3.zero;
                groundTilemap = grassTf.GetComponent<Tilemap>();
                groundTilemap.color = Color.white;
                groundTilemap.ClearAllTiles();
            }
            var fgTf = gridGo.transform.Find("Foreground");
            if (fgTf != null)
            {
                fgTf.name = "TownBoundary";
                fgTf.localPosition = Vector3.zero;
                wallTilemap = fgTf.GetComponent<Tilemap>();
                wallTilemap.color = Color.white;
                wallTilemap.ClearAllTiles();
                var wr = wallTilemap.GetComponent<TilemapRenderer>();
                if (wr != null) litMat = wr.sharedMaterial;
            }

            // Add seamless Dirt & Cobblestone RuleTile Tilemap layers (no colliders)
            dirtTilemap = CreateOverlayTilemap("DirtClearingTilemap", gridGo.transform, -4, litMat);
            roadTilemap = CreateOverlayTilemap("RoadCobbleTilemap", gridGo.transform, -3, litMat);
        }

        if (groundTilemap != null && litMat != null)
        {
            var groundRenderer = groundTilemap.GetComponent<TilemapRenderer>();
            if (groundRenderer != null)
            {
                groundRenderer.sharedMaterial = litMat;
                groundRenderer.sortingOrder = -5;
            }
        }

        // 1. Base Layer: seamless native Grass + scattered decor tufts
        if (groundTilemap != null && nativeGrass != null)
        {
            var rng = new System.Random(2026);
            for (int y = -12; y <= 12; y++)
            {
                for (int x = -18; x <= 18; x++)
                {
                    int r = rng.Next(100);
                    TileBase t = (r < 20 && decorTiles.Count > 0) ? decorTiles[r % decorTiles.Count] : nativeGrass;
                    groundTilemap.SetTile(new Vector3Int(x, y, 0), t);
                }
            }
            groundTilemap.RefreshAllTiles();
            EditorUtility.SetDirty(groundTilemap);
        }

        // 2. Dirt Clearings Layer: native project Cosmetics.asset RuleTile (auto-tiled grass edges!)
        if (dirtTilemap != null && dirtRuleTile != null)
        {
            for (int y = -7; y <= -3; y++)
                for (int x = -10; x <= -3; x++)
                    dirtTilemap.SetTile(new Vector3Int(x, y, 0), dirtRuleTile);

            for (int y = -4; y <= 2; y++)
                for (int x = 2; x <= 8; x++)
                    dirtTilemap.SetTile(new Vector3Int(x, y, 0), dirtRuleTile);

            dirtTilemap.RefreshAllTiles();
            EditorUtility.SetDirty(dirtTilemap);
        }

        // 3. Cobblestone Roads Layer: seamless 16-neighbor CobbleRoadRuleTile
        if (roadTilemap != null && cobbleRuleTile != null)
        {
            for (int y = -11; y <= 10; y++)
                for (int x = -1; x <= 1; x++)
                    roadTilemap.SetTile(new Vector3Int(x, y, 0), cobbleRuleTile);

            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                    roadTilemap.SetTile(new Vector3Int(x, y, 0), cobbleRuleTile);

            for (int y = 4; y <= 5; y++)
                for (int x = -8; x <= 12; x++)
                    roadTilemap.SetTile(new Vector3Int(x, y, 0), cobbleRuleTile);

            for (int y = -1; y <= 1; y++)
                for (int x = 1; x <= 17; x++)
                    roadTilemap.SetTile(new Vector3Int(x, y, 0), cobbleRuleTile);

            roadTilemap.RefreshAllTiles();
            EditorUtility.SetDirty(roadTilemap);
        }

        // Invisible collision boundary along outer tree line (keeps East exit road open)
        if (wallTilemap != null && nativeGrass != null)
        {
            for (int x = -18; x <= 18; x++)
            {
                wallTilemap.SetTile(new Vector3Int(x, 11, 0), nativeGrass);
                wallTilemap.SetTile(new Vector3Int(x, -11, 0), nativeGrass);
            }
            for (int y = -11; y <= 11; y++)
            {
                wallTilemap.SetTile(new Vector3Int(-17, y, 0), nativeGrass);
                if (y < -2 || y > 2) wallTilemap.SetTile(new Vector3Int(17, y, 0), nativeGrass);
            }
            wallTilemap.RefreshAllTiles();
            EditorUtility.SetDirty(wallTilemap);
        }

        var propsRoot = new GameObject("DestroyedTownProps");
        var houseSprites = LoadSpritesSorted(HousesPath, "DestroyedHouse_");
        var rubbleSprites = LoadSpritesSorted(RubblePath, "Rubble_");

        // 1. Place Dense Town Houses & Cottages lining the streets (8 ruined houses!)
        var housePlacements = new (int idx, float x, float y, bool fireAndSmoke)[]
        {
            (0, -10.5f,  5.2f, true),   // NW burning wooden cottage
            (2,  -5.2f,  6.2f, false),  // North-West townhouse
            (1,   3.8f,  5.8f, true),   // North-East burnt stone building
            (0,   9.4f,  6.0f, false),  // East cottage near watchtower
            (2, -10.2f, -3.5f, true),   // SW collapsed shingle house
            (1,  -5.4f, -6.5f, false),  // South-West ruined stone house
            (3,   8.8f, -5.0f, true),   // SE large stone tavern/hall ruins
            (0,   4.0f, -6.5f, false),  // South-East cottage
        };
        foreach (var hp in housePlacements)
        {
            if (hp.idx >= houseSprites.Count) continue;
            var sp = houseSprites[hp.idx];
            var go = SpawnProp(sp.name, sp, propsRoot.transform, new Vector3(hp.x, hp.y, 0f), 0, litMat, true, 0.85f, 0.55f, 0.28f);
            if (hp.fireAndSmoke)
                AttachFireAndSmoke(go.transform, new Vector3(-0.35f, 1.35f, 0f), 4.6f, 1.75f);
        }

        // 2. Typical Town Structures: Market Stalls, Blacksmith Forge, Broken Cart, Street Lamps, Watchtower, Stone Well, Tents
        if (props.watchtower != null)
            SpawnProp("TownProp_Watchtower", props.watchtower, propsRoot.transform, new Vector3(12.6f, 2.8f, 0f), 0, litMat, true, 0.72f, 0.40f, 0.20f);
        if (props.stoneWell != null)
            SpawnProp("TownProp_StoneWell", props.stoneWell, propsRoot.transform, new Vector3(2.2f, -0.5f, 0f), 0, litMat, true, 0.80f, 0.45f, 0.25f);
        if (props.marketStall != null)
        {
            SpawnProp("TownProp_MarketStall_1", props.marketStall, propsRoot.transform, new Vector3(-3.8f, 2.8f, 0f), 0, litMat, true, 0.85f, 0.45f, 0.20f);
            SpawnProp("TownProp_MarketStall_2", props.marketStall, propsRoot.transform, new Vector3(-0.4f, 2.8f, 0f), 0, litMat, true, 0.85f, 0.45f, 0.20f);
        }
        if (props.blacksmith != null)
        {
            var forge = SpawnProp("TownProp_BlacksmithForge", props.blacksmith, propsRoot.transform, new Vector3(-6.2f, 1.6f, 0f), 0, litMat, true, 0.85f, 0.50f, 0.22f);
            AttachFireAndSmoke(forge.transform, new Vector3(-0.45f, 0.4f, 0f), 3.2f, 1.4f, true);
        }
        if (props.brokenCart != null)
            SpawnProp("TownProp_BrokenCart", props.brokenCart, propsRoot.transform, new Vector3(3.4f, -2.6f, 0f), 0, litMat, true, 0.80f, 0.45f, 0.20f);
        if (props.streetLamp != null)
        {
            foreach (var lp in new[] { new Vector3(-2.1f, 3.2f, 0f), new Vector3(2.1f, 3.2f, 0f), new Vector3(-2.1f, -3.2f, 0f), new Vector3(2.1f, -3.2f, 0f), new Vector3(11.2f, 1.4f, 0f) })
            {
                var lamp = SpawnProp("TownProp_StreetLamp", props.streetLamp, propsRoot.transform, lp, 0, litMat, true, 0.45f, 0.30f, 0.12f);
                var lObj = new GameObject("LampLight");
                lObj.transform.SetParent(lamp.transform, false);
                lObj.transform.localPosition = new Vector3(0.15f, 1.85f, 0f);
                var l2d = lObj.AddComponent<Light2D>();
                l2d.lightType = Light2D.LightType.Point;
                l2d.color = new Color(1.0f, 0.78f, 0.36f, 1f);
                l2d.intensity = 1.25f;
                l2d.pointLightOuterRadius = 3.8f;
            }
        }
        if (props.tent != null)
        {
            SpawnProp("TownProp_Tent_West", props.tent, propsRoot.transform, new Vector3(7.2f, 1.4f, 0f), 0, litMat, true, 0.82f, 0.45f, 0.22f);
            SpawnProp("TownProp_Tent_East", props.tent, propsRoot.transform, new Vector3(9.4f, 1.3f, 0f), 0, litMat, true, 0.82f, 0.45f, 0.22f);
        }
        if (props.campfire != null)
        {
            var camp = SpawnProp("TownProp_Campfire", props.campfire, propsRoot.transform, new Vector3(6.8f, 2.2f, 0f), -1, litMat, false);
            AttachFireAndSmoke(camp.transform, new Vector3(0f, 0.12f, 0f), 3.6f, 1.55f);
        }
        if (props.fallenLogs != null)
            SpawnProp("TownProp_FallenLogs", props.fallenLogs, propsRoot.transform, new Vector3(2.2f, -3.4f, 0f), -2, litMat, false);

        // Fallen Dead NPCs (Town Guards, Archers, Villagers)
        (Sprite spr, float x, float y, string label)[] deadNpcs = {
            (props.deadGuard,    -1.2f,  1.2f, "DeadNPC_Guard_Plaza"),
            (props.deadArcher,    3.6f,  2.2f, "DeadNPC_Archer_East"),
            (props.deadVillager, -7.8f,  3.2f, "DeadNPC_Villager_NW"),
            (props.deadVillager, -7.2f, -3.8f, "DeadNPC_Villager_SW"),
            (props.deadGuard,     7.2f, -3.6f, "DeadNPC_Guard_SE"),
            (props.deadArcher,   11.6f, -0.4f, "DeadNPC_Archer_Gate"),
        };
        foreach (var dn in deadNpcs)
        {
            if (dn.spr != null)
                SpawnProp(dn.label, dn.spr, propsRoot.transform, new Vector3(dn.x, dn.y, 0f), -1, litMat, false);
        }

        // 3. NATIVE Project Fences, Barrels & Crates
        var fenceSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Objects and buildings/Fences/spr_front_fence.png");
        if (fenceSprite != null)
        {
            foreach (float fx in new[] { -6.5f, -4.5f, 3.5f, 5.5f })
                SpawnProp("Fence_S", fenceSprite, propsRoot.transform, new Vector3(fx, -7.8f, 0f), 0, litMat, true, 0.9f, 0.45f, 0.2f);
            SpawnProp("Fence_NW", fenceSprite, propsRoot.transform, new Vector3(-4.5f, 6.8f, 0f), 0, litMat, true, 0.9f, 0.45f, 0.2f);
        }
        if (props.stoneWallH != null)
        {
            SpawnProp("TownProp_StoneWall_SW", props.stoneWallH, propsRoot.transform, new Vector3(-12.2f, -7.2f, 0f), 0, litMat, true, 0.9f, 0.5f, 0.25f);
            SpawnProp("TownProp_StoneWall_SE", props.stoneWallH, propsRoot.transform, new Vector3(12.0f, -7.2f, 0f), 0, litMat, true, 0.9f, 0.5f, 0.25f);
        }

        string[] barrelCratePrefabs = {
            "Assets/Prefabs/Barrels and Crates/Barrel 2.prefab",
            "Assets/Prefabs/Barrels and Crates/Crate 1.prefab",
            "Assets/Prefabs/Barrels and Crates/Crate 2.prefab",
            "Assets/Prefabs/Barrels and Crates/Crate 3.prefab"
        };
        (int pIdx, float x, float y)[] crateSpawns = {
            (0, -6.8f, 4.4f), (1, -6.0f, 4.3f),
            (2,  5.8f, 5.2f), (0,  6.5f, 5.0f),
            (3, -6.4f, -4.2f), (1, 10.6f, 1.4f)
        };
        foreach (var cs in crateSpawns)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(barrelCratePrefabs[cs.pIdx]);
            if (pf != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, propsRoot.transform);
                inst.transform.position = new Vector3(cs.x, cs.y, 0f);
            }
        }

        // 4. Rubble, Broken Stone Fragments & Smoldering Street Fires
        var rubblePlacements = new (int idx, float x, float y, bool solid, bool smolderFire)[]
        {
            (4,  -3.5f,  1.8f, true,  false),
            (6,   2.2f,  1.4f, true,  false),
            (10, -3.2f, -7.4f, true,  false),
            (0,  -4.2f, -2.5f, false, false),
            (1,   5.2f, -1.5f, false, false),
            (2,  -5.8f, -1.0f, true,  false),
            (3,   4.8f,  1.4f, true,  false),
            (9,  -7.2f, -4.8f, false, false),
            (7,  -2.2f,  1.2f, true,  false), // Burnt beams in plaza
            (11, -2.4f,  0.6f, false, true),  // Smoldering ash + embers in plaza
            (11, -5.8f,  3.8f, false, true),  // Smoldering ash + embers NW road
            (11,  5.6f, -3.6f, false, true),  // Smoldering ash + embers SE yard
            (11,  0.6f, -5.8f, false, true),  // Smoldering ash + embers south road
        };
        foreach (var rp in rubblePlacements)
        {
            if (rp.idx >= rubbleSprites.Count) continue;
            var rGo = SpawnProp(rubbleSprites[rp.idx].name, rubbleSprites[rp.idx], propsRoot.transform, new Vector3(rp.x, rp.y, 0f), -1, litMat, rp.solid, 0.8f, 0.65f, 0f);
            if (rp.smolderFire)
                AttachFireAndSmoke(rGo.transform, new Vector3(0f, 0.1f, 0f), 4.0f, 1.85f, true);
        }

        // Native project Torches along the ruined town crossroads
        var torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cosmetic/Torche.prefab");
        if (torchPrefab != null)
        {
            foreach (var tp in new[] { new Vector3(-2.1f, -3.2f, 0f), new Vector3(2.1f, 3.2f, 0f), new Vector3(11.4f, 1.5f, 0f) })
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(torchPrefab, propsRoot.transform);
                inst.transform.position = tp;
            }
        }

        // 5. ONLY the copied & recolored Autumn Ruin Tree framing the town perimeter!
        var treeRoot = new GameObject("ForestBorder").transform;
        treeRoot.SetParent(propsRoot.transform);
        var singleTreePrefab = autumnTreePrefab != null
            ? autumnTreePrefab
            : AssetDatabase.LoadAssetAtPath<GameObject>(AutumnTreeOutPrefab);
        var bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Vegetations/Bush.prefab");

        var treeRng = new System.Random(9001);
        void SpawnNativeTree(float x, float y)
        {
            if (singleTreePrefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(singleTreePrefab, treeRoot);
            inst.transform.position = new Vector3(x, y, 0f);
        }

        for (float x = -16.2f; x <= 16.2f; x += 2.3f)
            SpawnNativeTree(x, 9.2f + (float)(treeRng.NextDouble() * 1.1 - 0.4));

        for (float x = -16.2f; x <= 16.2f; x += 2.4f)
        {
            if (Mathf.Abs(x) < 1.8f) continue;
            SpawnNativeTree(x, -9.4f + (float)(treeRng.NextDouble() * 0.9 - 0.4));
        }

        for (float y = -7.6f; y <= 7.6f; y += 2.3f)
        {
            SpawnNativeTree(-15.0f + (float)(treeRng.NextDouble() * 1.0 - 0.5), y);
            if (Mathf.Abs(y) > 2.2f)
                SpawnNativeTree(15.0f + (float)(treeRng.NextDouble() * 1.0 - 0.5), y);
        }

        if (bushPrefab != null)
        {
            Vector2[] bushCoords = {
                new(-13.0f, 6.2f), new(-13.2f, 1.5f), new(-12.6f, -5.5f), new(-1.8f, 6.8f),
                new(7.5f, 6.5f), new(11.5f, 5.5f), new(12.6f, -2.5f), new(3.2f, -6.5f), new(-4.5f, -5.8f)
            };
            foreach (var bc in bushCoords)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(bushPrefab, treeRoot);
                inst.transform.position = new Vector3(bc.x, bc.y, 0f);
            }
        }

        var playerGo = GameObject.Find("Player");
        if (playerGo != null) playerGo.transform.position = new Vector3(0f, 0f, 0f);
        var dogGo = GameObject.Find("Dog");
        if (dogGo != null) dogGo.SetActive(false);

        var exitGo = GameObject.Find("AreaExit_Scene4");
        if (exitGo != null)
        {
            exitGo.name = "AreaExit_ToTutorial";
            exitGo.transform.position = new Vector3(15.5f, 0f, 0f);
            var areaExit = exitGo.GetComponent<AreaExit>();
            if (areaExit != null)
            {
                var so = new SerializedObject(areaExit);
                var arrProp = so.FindProperty("sceneToLoad");
                if (arrProp != null) { arrProp.arraySize = 1; arrProp.GetArrayElementAtIndex(0).stringValue = "Tutorial"; }
                var transProp = so.FindProperty("sceneTransitionName");
                if (transProp != null) transProp.stringValue = "TutorialEntry";
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Scene1-style dramatic cool twilight Global Light 2D so burning fires & embers pop!
        var globalLightGo = GameObject.Find("Global Light 2D");
        if (globalLightGo != null)
        {
            var gl = globalLightGo.GetComponent<Light2D>();
            if (gl != null)
            {
                gl.intensity = 0.70f;
                gl.color = new Color(0.46f, 0.58f, 0.90f, 1f);
            }
        }

        // Town-wide drifting ash & floating embers atmosphere
        CreateTownAtmosphereParticles(propsRoot.transform);

        var confinerGo = GameObject.Find("Camera Confiner");
        if (confinerGo != null)
        {
            var poly = confinerGo.GetComponent<PolygonCollider2D>();
            if (poly != null)
            {
                poly.points = new[]
                {
                    new Vector2(-17f, -11f),
                    new Vector2(17f, -11f),
                    new Vector2(17f, 11f),
                    new Vector2(-17f, 11f)
                };
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, Place1Scene);
    }

    private static Tilemap CreateOverlayTilemap(string name, Transform parent, int sortingOrder, Material mat)
    {
        var existing = parent.Find(name);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tm = go.AddComponent<Tilemap>();
        var tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = sortingOrder;
        if (mat != null) tr.sharedMaterial = mat;
        return tm;
    }

    private static GameObject SpawnProp(string name, Sprite sp, Transform parent, Vector3 pos, int sortingOrder, Material mat,
        bool addCollider = false, float colScaleX = 0.8f, float colScaleY = 0.5f, float colOffsetY = 0.25f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = sortingOrder;
        if (mat != null) sr.sharedMaterial = mat;
        if (addCollider && sp != null)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(sp.bounds.size.x * colScaleX, sp.bounds.size.y * colScaleY);
            col.offset = new Vector2(0f, sp.bounds.size.y * colOffsetY);
        }
        return go;
    }

    private static void AttachFireAndSmoke(Transform parent, Vector3 localOffset, float lightRadius, float lightIntensity, bool smallPile = false)
    {
        var fireGo = new GameObject("RuinsFireAndSmoke");
        fireGo.transform.SetParent(parent, false);
        fireGo.transform.localPosition = localOffset;

        var l2d = fireGo.AddComponent<Light2D>();
        l2d.lightType = Light2D.LightType.Point;
        l2d.color = new Color(1.0f, 0.52f, 0.14f, 1f);
        l2d.intensity = lightIntensity * 1.35f;
        l2d.pointLightOuterRadius = lightRadius * 1.25f;
        l2d.pointLightInnerRadius = 0.75f;

        // 1. Vivid Fire Flames (FlameWisp)
        var flamePs = ParticleVfxFactory.CreateConfiguredParticleSystem("RuinsFlamePS", fireGo.transform, ParticleShapeKind.FlameWisp, 5);
        flamePs.transform.localPosition = Vector3.zero;
        var fm = flamePs.main;
        fm.loop = true;
        fm.playOnAwake = true;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.60f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        fm.startSize = smallPile ? new ParticleSystem.MinMaxCurve(0.28f, 0.52f) : new ParticleSystem.MinMaxCurve(0.45f, 0.88f);
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.25f, 0.96f), new Color(1f, 0.34f, 0.08f, 0.94f));
        var fe = flamePs.emission;
        fe.enabled = true;
        fe.rateOverTime = smallPile ? 10f : 18f;
        var fs = flamePs.shape;
        fs.enabled = true;
        fs.shapeType = ParticleSystemShapeType.Circle;
        fs.radius = smallPile ? 0.22f : 0.45f;
        var fv = flamePs.velocityOverLifetime;
        fv.enabled = true;
        fv.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        fv.y = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
        fv.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        // 2. Thick Rising Smoke Plumes (SoftGlowOrb)
        var smokePs = ParticleVfxFactory.CreateConfiguredParticleSystem("RuinsSmokePS", fireGo.transform, ParticleShapeKind.SoftGlowOrb, 6);
        smokePs.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        var main = smokePs.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
        main.startSize = smallPile ? new ParticleSystem.MinMaxCurve(0.45f, 0.85f) : new ParticleSystem.MinMaxCurve(0.75f, 1.55f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.28f, 0.28f, 0.32f, 0.52f), new Color(0.48f, 0.48f, 0.52f, 0.38f));
        main.gravityModifier = -0.05f;
        var em = smokePs.emission;
        em.enabled = true;
        em.rateOverTime = smallPile ? 5f : 9f;
        var shape = smokePs.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = smallPile ? 0.2f : 0.38f;
        var vel = smokePs.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        vel.y = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        // 3. Rising Glowing Embers (SharpSpark)
        var emberPs = ParticleVfxFactory.CreateConfiguredParticleSystem("RuinsEmbersPS", fireGo.transform, ParticleShapeKind.SharpSpark, 7);
        emberPs.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        var emm = emberPs.main;
        emm.loop = true;
        emm.playOnAwake = true;
        emm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
        emm.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.4f);
        emm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        emm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.22f, 0.98f), new Color(1f, 0.36f, 0.10f, 0.95f));
        var eme = emberPs.emission;
        eme.enabled = true;
        eme.rateOverTime = smallPile ? 6f : 12f;
        var ems = emberPs.shape;
        ems.enabled = true;
        ems.shapeType = ParticleSystemShapeType.Circle;
        ems.radius = smallPile ? 0.25f : 0.5f;
        var emv = emberPs.velocityOverLifetime;
        emv.enabled = true;
        emv.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.8f);
        emv.y = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        emv.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    private static void CreateTownAtmosphereParticles(Transform parent)
    {
        var ashPs = ParticleVfxFactory.CreateConfiguredParticleSystem("TownDriftingAshPS", parent, ParticleShapeKind.SoftGlowOrb, 12);
        ashPs.transform.position = new Vector3(0f, 0f, 0f);
        var am = ashPs.main;
        am.loop = true;
        am.playOnAwake = true;
        am.maxParticles = 120;
        am.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.0f);
        am.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        am.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        am.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.75f, 0.78f, 0.42f), new Color(1f, 0.58f, 0.20f, 0.72f));
        var ae = ashPs.emission;
        ae.enabled = true;
        ae.rateOverTime = 24f;
        var ashShape = ashPs.shape;
        ashShape.enabled = true;
        ashShape.shapeType = ParticleSystemShapeType.Box;
        ashShape.scale = new Vector3(32f, 20f, 1f);
        var av = ashPs.velocityOverLifetime;
        av.enabled = true;
        av.x = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
        av.y = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f);
        av.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    private static void UpdateBuildSettings()
    {
        var desiredPaths = new[]
        {
            "Assets/Scenes/MainMenu.unity",
            Place1Scene,
            TutorialScene,
            "Assets/Scenes/Scene1.unity",
            "Assets/Scenes/Scene2.unity",
            "Assets/Scenes/Scene3.unity",
            "Assets/Scenes/Scene4.unity",
            "Assets/Scenes/GameWin.unity",
            "Assets/Scenes/GameWinHidden.unity",
            "Assets/Scenes/GameOver.unity"
        };
        var buildScenes = new List<EditorBuildSettingsScene>();
        foreach (var p in desiredPaths)
            if (File.Exists(p)) buildScenes.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    public static void DisableCompanionsInScenes()
    {
        string[] paths = { Place1Scene, TutorialScene };
        foreach (var path in paths)
        {
            if (!File.Exists(path)) continue;
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var dog = GameObject.Find("Dog");
            if (dog != null) dog.SetActive(false);
            var chicken = GameObject.Find("Chicken");
            if (chicken != null) chicken.SetActive(false);
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc, path);
        }
        EditorSceneManager.OpenScene(Place1Scene, OpenSceneMode.Single);
    }

    private static void FillDisc(Texture2D tex, int cx, int cy, int r, Color32 c)
    {
        int r2 = r * r;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r2 && cx + x >= 0 && cx + x < tex.width && cy + y >= 0 && cy + y < tex.height)
                    tex.SetPixel(cx + x, cy + y, c);
    }

    private static void FillEllipse(Texture2D tex, int cx, int cy, int rx, int ry, Color32 c)
    {
        if (rx <= 0 || ry <= 0) return;
        for (int y = -ry; y <= ry; y++)
            for (int x = -rx; x <= rx; x++)
                if ((x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry) <= 1f && cx + x >= 0 && cx + x < tex.width && cy + y >= 0 && cy + y < tex.height)
                    tex.SetPixel(cx + x, cy + y, c);
    }

    private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color32 c)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                    tex.SetPixel(px, py, c);
    }

    private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color32 c, int width)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        if (steps == 0) { FillDisc(tex, x0, y0, Mathf.Max(0, width / 2), c); return; }
        int rad = Mathf.Max(0, width / 2);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
            if (rad == 0 && px >= 0 && px < tex.width && py >= 0 && py < tex.height) tex.SetPixel(px, py, c);
            else FillDisc(tex, px, py, rad, c);
        }
    }
}
