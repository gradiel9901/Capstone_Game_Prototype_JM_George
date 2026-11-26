using UnityEngine;

public enum ParticleShapeKind
{
    SoftGlowOrb = 0,
    FlameWisp = 1,
    SharpSpark = 2
}

public static class ParticleVfxFactory
{
    private static readonly Texture2D[] CachedTextures = new Texture2D[3];
    private static readonly Material[] CachedMaterials = new Material[3];

    public static Material GetParticleMaterial(ParticleShapeKind kind)
    {
        int idx = (int)kind;
        if (CachedMaterials[idx] != null && CachedMaterials[idx].mainTexture != null)
        {
            return CachedMaterials[idx];
        }

        Texture2D tex = GetOrBuildTexture(kind);
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        var mat = new Material(shader);
        mat.mainTexture = tex;
        CachedMaterials[idx] = mat;
        return mat;
    }

    public static ParticleSystem CreateConfiguredParticleSystem(string name, Transform parent, ParticleShapeKind kind, int sortingOrder = 18)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var curve = new AnimationCurve(
            new Keyframe(0f, 0.7f),
            new Keyframe(0.25f, 1.0f),
            new Keyframe(1f, 0.0f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var colOverLifetime = ps.colorOverLifetime;
        colOverLifetime.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = sortingOrder;
        renderer.material = GetParticleMaterial(kind);
        return ps;
    }

    private static Texture2D GetOrBuildTexture(ParticleShapeKind kind)
    {
        int idx = (int)kind;
        if (CachedTextures[idx] != null) return CachedTextures[idx];

        string resName = kind switch
        {
            ParticleShapeKind.FlameWisp => "VFX/Particles/FlameWisp",
            ParticleShapeKind.SharpSpark => "VFX/Particles/SharpSpark",
            _ => "VFX/Particles/SoftGlowOrb"
        };

        Texture2D loaded = Resources.Load<Texture2D>(resName);
        if (loaded != null)
        {
            CachedTextures[idx] = loaded;
            return loaded;
        }

        // Fallback procedural radial soft orb/flame texture so no square/box particle is ever rendered
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - 31.5f) / 30f;
                float ny = (y - 31.5f) / 30f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = d < 1f ? Mathf.Pow(1f - d, 2.2f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        CachedTextures[idx] = tex;
        return tex;
    }
}
