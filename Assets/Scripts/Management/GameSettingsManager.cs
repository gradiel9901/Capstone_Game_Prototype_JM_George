using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persists Graphics, Sound, and Keybind settings for QUESTY using PlayerPrefs.
/// </summary>
public static class GameSettingsManager
{
    public static readonly (int w, int h, string label)[] Resolutions =
    {
        (1920, 1080, "1920 x 1080"),
        (1600, 900,  "1600 x 900"),
        (1280, 720,  "1280 x 720")
    };

    public static readonly (string action, string defaultKey)[] DefaultKeybinds =
    {
        ("Move Up", "W"),
        ("Move Down", "S"),
        ("Move Left", "A"),
        ("Move Right", "D"),
        ("Attack", "J"),
        ("Dash", "K"),
        ("Skill Q", "Q"),
        ("Skill E", "E"),
        ("Interact", "E"),
        ("Inventory", "Tab")
    };

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt("Questy_Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt("Questy_Fullscreen", value ? 1 : 0); ApplyGraphics(); }
    }

    public static int ResolutionIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("Questy_ResIdx", 0), 0, Resolutions.Length - 1);
        set { PlayerPrefs.SetInt("Questy_ResIdx", Mathf.Clamp(value, 0, Resolutions.Length - 1)); ApplyGraphics(); }
    }

    public static int QualityIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("Questy_Quality", 2), 0, 2);
        set { PlayerPrefs.SetInt("Questy_Quality", Mathf.Clamp(value, 0, 2)); ApplyGraphics(); }
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt("Questy_VSync", 1) == 1;
        set { PlayerPrefs.SetInt("Questy_VSync", value ? 1 : 0); ApplyGraphics(); }
    }

    public static float MasterVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Questy_MasterVol", 0.85f));
        set { PlayerPrefs.SetFloat("Questy_MasterVol", Mathf.Clamp01(value)); ApplySound(); }
    }

    public static float MusicVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Questy_MusicVol", 0.75f));
        set { PlayerPrefs.SetFloat("Questy_MusicVol", Mathf.Clamp01(value)); ApplySound(); }
    }

    public static float SfxVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat("Questy_SfxVol", 0.90f));
        set { PlayerPrefs.SetFloat("Questy_SfxVol", Mathf.Clamp01(value)); ApplySound(); }
    }

    public static string GetKeybind(string action)
    {
        string fallback = "?";
        for (int i = 0; i < DefaultKeybinds.Length; i++)
        {
            if (DefaultKeybinds[i].action == action) { fallback = DefaultKeybinds[i].defaultKey; break; }
        }
        return PlayerPrefs.GetString($"Questy_Key_{action}", fallback);
    }

    public static void SetKeybind(string action, string keyLabel)
    {
        if (string.IsNullOrEmpty(action) || string.IsNullOrEmpty(keyLabel)) return;
        PlayerPrefs.SetString($"Questy_Key_{action}", keyLabel);
        PlayerPrefs.Save();
    }

    public static void ResetKeybinds()
    {
        for (int i = 0; i < DefaultKeybinds.Length; i++)
        {
            PlayerPrefs.SetString($"Questy_Key_{DefaultKeybinds[i].action}", DefaultKeybinds[i].defaultKey);
        }
        PlayerPrefs.Save();
    }

    public static void ApplyGraphics()
    {
        var r = Resolutions[ResolutionIndex];
        Screen.SetResolution(r.w, r.h, Fullscreen);
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(Mathf.Min(QualityIndex, maxQ), true);
        PlayerPrefs.Save();
    }

    public static void ApplySound()
    {
        AudioListener.volume = MasterVolume;
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedSettingsOnBoot()
    {
        AudioListener.volume = MasterVolume;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
    }
}
