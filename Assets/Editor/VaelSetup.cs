using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class VaelSetup
{
    private const float VaelPPU = 158.6f;

    private const string WalkTexPath   = "Assets/Sprites/Updated/Vael/vael_walk.png";
    private const string AttackTexPath = "Assets/Sprites/Updated/Vael/vael_attack.png";
    private const string DashTexPath   = "Assets/Sprites/Updated/Vael/vael_dash.png";

    private const string RunningAnimPath = "Assets/Animations/Player/Running.anim";
    private const string AttackAnimPath  = "Assets/Animations/Player/Attack.anim";
    private const string DashAnimPath    = "Assets/Animations/Player/Dash.anim";
    private const string ControllerPath  = "Assets/Animations/Player/Player.controller";

    public static void Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // 1. Slice Walk (8 alternating 2-step frames: 240x360 each), Attack (6 frames: 341x360 each), Dash (6 frames: 365x360 each)
        var walkSprites   = SliceStrip(WalkTexPath,   "vael_walk_",   8, 240, 360);
        var attackSprites = SliceStrip(AttackTexPath, "vael_attack_", 6, 341, 360);
        var dashSprites   = SliceStrip(DashTexPath,   "vael_dash_",   6, 365, 360);

        // 2. Build/Update Animation Clips (16 FPS over 8 frames = 0.50s 2-step cycle matching 1.60m stride @ moveSpeed 3.2!)
        var runClip     = UpdateOrCreateClip(RunningAnimPath, walkSprites,   16f, true);
        var attackClip  = UpdateOrCreateClip(AttackAnimPath,  attackSprites, 18f, false);
        var dashClip    = UpdateOrCreateClip(DashAnimPath,    dashSprites,   24f, false);

        // 3. Wire Attack & Dash into Player.controller
        WireAnimatorController(runClip, attackClip, dashClip);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[VaelSetup] Done! Walk={walkSprites.Count}, Attack={attackSprites.Count}, Dash={dashSprites.Count}");
    }

    private static List<Sprite> SliceStrip(string assetPath, string prefix, int count, int cellW, int cellH)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) throw new Exception("Missing texture at " + assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.spritePixelsPerUnit = VaelPPU;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null) throw new Exception("No ISpriteEditorDataProvider for " + assetPath);

        dataProvider.InitSpriteEditorDataProvider();

        var editCap = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCap == null) throw new Exception("ISpriteFrameEditCapability not supported on " + assetPath);

        var cap = editCap.GetEditCapability();
        if (!cap.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !cap.HasCapability(EEditCapability.EditSpriteName) ||
            !cap.HasCapability(EEditCapability.EditSpriteRect) ||
            !cap.HasCapability(EEditCapability.EditPivot))
        {
            throw new Exception("Missing required sprite edit capabilities on " + assetPath);
        }

        var rects = new SpriteRect[count];
        for (int i = 0; i < count; i++)
        {
            rects[i] = new SpriteRect
            {
                name = $"{prefix}{i}",
                spriteID = GUID.Generate(),
                rect = new Rect(i * cellW, 0, cellW, cellH),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }

        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        (dataProvider.targetObject as AssetImporter)?.SaveAndReimport();

        var loaded = new List<Sprite>();
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is Sprite sp) loaded.Add(sp);
        }
        loaded.Sort((a, b) =>
        {
            if (int.TryParse(a.name.Replace(prefix, ""), out int ia) &&
                int.TryParse(b.name.Replace(prefix, ""), out int ib))
                return ia.CompareTo(ib);
            return string.Compare(a.name, b.name, StringComparison.Ordinal);
        });
        return loaded;
    }

    private static AnimationClip UpdateOrCreateClip(string clipPath, List<Sprite> sprites, float fps, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / fps,
                value = sprites[i]
            };
        }

        clip.frameRate = fps;
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip UpdateOrCreateClipTimed(string clipPath, List<Sprite> sprites, float[] times, float loopDuration, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        // Add end keyframe holding last sprite up to loopDuration so Unity loops evenly
        int kfCount = sprites.Count + 1;
        var keyframes = new ObjectReferenceKeyframe[kfCount];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = times[i],
                value = sprites[i]
            };
        }
        keyframes[sprites.Count] = new ObjectReferenceKeyframe
        {
            time = loopDuration,
            value = sprites[0]
        };

        clip.frameRate = 60f;
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void WireAnimatorController(AnimationClip runClip, AnimationClip attackClip, AnimationClip dashClip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) throw new Exception("Missing Player.controller at " + ControllerPath);

        EnsureParameter(controller, "Attack",    AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Dash",      AnimatorControllerParameterType.Trigger);
        EnsureFloatParameter(controller, "walkSpeed", 1f);

        var sm = controller.layers[0].stateMachine;

        AnimatorState idleState = null;
        AnimatorState runState  = null;
        AnimatorState atkState  = null;
        AnimatorState dashState = null;

        foreach (var child in sm.states)
        {
            if (child.state.name == "Idle")    idleState = child.state;
            if (child.state.name == "Running") runState  = child.state;
            if (child.state.name == "Attack")  atkState  = child.state;
            if (child.state.name == "Dash")    dashState = child.state;
        }

        if (runState != null)
        {
            runState.motion = runClip;
            runState.speed = 1f;
            runState.speedParameterActive = true;
            runState.speedParameter = "walkSpeed";
        }

        if (atkState == null)
        {
            atkState = sm.AddState("Attack", new Vector3(600, 120, 0));
            atkState.motion = attackClip;
            var anyToAtk = sm.AddAnyStateTransition(atkState);
            anyToAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            anyToAtk.hasExitTime = false;
            anyToAtk.duration = 0f;
            anyToAtk.canTransitionToSelf = false;

            if (idleState != null)
            {
                var atkToIdle = atkState.AddTransition(idleState);
                atkToIdle.hasExitTime = true;
                atkToIdle.exitTime = 0.95f;
                atkToIdle.duration = 0f;
            }
        }
        else
        {
            atkState.motion = attackClip;
        }

        if (dashState == null)
        {
            dashState = sm.AddState("Dash", new Vector3(600, 220, 0));
            dashState.motion = dashClip;
            var anyToDash = sm.AddAnyStateTransition(dashState);
            anyToDash.AddCondition(AnimatorConditionMode.If, 0, "Dash");
            anyToDash.hasExitTime = false;
            anyToDash.duration = 0f;
            anyToDash.canTransitionToSelf = false;

            if (idleState != null)
            {
                var dashToIdle = dashState.AddTransition(idleState);
                dashToIdle.hasExitTime = true;
                dashToIdle.exitTime = 0.95f;
                dashToIdle.duration = 0f;
            }
        }
        else
        {
            dashState.motion = dashClip;
        }

        EditorUtility.SetDirty(controller);
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (var p in controller.parameters)
        {
            if (p.name == name) return;
        }
        controller.AddParameter(name, type);
    }

    private static void EnsureFloatParameter(AnimatorController controller, string name, float defaultValue)
    {
        foreach (var p in controller.parameters)
        {
            if (p.name == name) return;
        }
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = name,
            type = AnimatorControllerParameterType.Float,
            defaultFloat = defaultValue
        });
    }
}
