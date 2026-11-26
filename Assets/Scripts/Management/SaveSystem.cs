using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveSlotData
{
    public int slotIndex = 1;
    public string sceneName = "Place 1";
    public string chapterTitle = "Ch. I — Vaelwood Clearing";
    public string journalExcerpt = "Awoke beneath the shattered canopy with only a worn blade.";
    public string savedAt = "";
    public int playerHp = 100;
    public int playerMaxHp = 100;
    public float playerPosX = 0f;
    public float playerPosY = 0f;
    public bool hasDawnshard = false;

    // Rich collections supported cleanly by Newtonsoft.Json
    public List<string> unlockedWeapons = new List<string>();
    public List<string> questItems = new List<string>();
    public Dictionary<string, bool> storyFlags = new Dictionary<string, bool>();
}

/// <summary>
/// Newtonsoft.Json-backed Save System for QUESTY (3 Journal Slots).
/// Saves pretty-printed JSON files to Application.persistentDataPath/Saves/slot_N.json.
/// </summary>
public static class SaveSystem
{
    public const int MaxSlots = 3;
    public static int ActiveSlotIndex { get; private set; } = 1;

    private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        ObjectCreationHandling = ObjectCreationHandling.Replace,
        MissingMemberHandling = MissingMemberHandling.Ignore
    };

    private static string SavesFolder => Path.Combine(Application.persistentDataPath, "Saves");

    private static string GetSlotPath(int slotIndex)
    {
        return Path.Combine(SavesFolder, $"slot_{Mathf.Clamp(slotIndex, 1, MaxSlots)}.json");
    }

    public static bool SlotExists(int slotIndex)
    {
        return File.Exists(GetSlotPath(slotIndex));
    }

    public static bool HasAnySave()
    {
        for (int i = 1; i <= MaxSlots; i++)
        {
            if (SlotExists(i)) return true;
        }
        return false;
    }

    public static SaveSlotData LoadSlotData(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (!File.Exists(path)) return null;
        try
        {
            string json = File.ReadAllText(path);
            var data = JsonConvert.DeserializeObject<SaveSlotData>(json, JsonSettings);
            if (data != null)
            {
                data.slotIndex = slotIndex;
                if (data.unlockedWeapons == null) data.unlockedWeapons = new List<string>();
                if (data.questItems == null) data.questItems = new List<string>();
                if (data.storyFlags == null) data.storyFlags = new Dictionary<string, bool>();
            }
            return data;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveSystem] Failed reading slot {slotIndex} via Newtonsoft.Json: {ex.Message}");
            return null;
        }
    }

    public static SaveSlotData GetMostRecentSave()
    {
        SaveSlotData best = null;
        DateTime bestTime = DateTime.MinValue;
        for (int i = 1; i <= MaxSlots; i++)
        {
            string path = GetSlotPath(i);
            if (!File.Exists(path)) continue;
            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (writeTime >= bestTime)
            {
                var data = LoadSlotData(i);
                if (data != null)
                {
                    bestTime = writeTime;
                    best = data;
                }
            }
        }
        return best;
    }

    public static void SaveToSlot(int slotIndex, SaveSlotData data)
    {
        if (data == null) return;
        try
        {
            Directory.CreateDirectory(SavesFolder);
            data.slotIndex = Mathf.Clamp(slotIndex, 1, MaxSlots);
            if (string.IsNullOrEmpty(data.savedAt))
                data.savedAt = DateTime.Now.ToString("MMM dd, yyyy • HH:mm");

            string json = JsonConvert.SerializeObject(data, JsonSettings);
            File.WriteAllText(GetSlotPath(data.slotIndex), json);
            ActiveSlotIndex = data.slotIndex;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveSystem] Failed saving slot {slotIndex} via Newtonsoft.Json: {ex.Message}");
        }
    }

    public static void DeleteSlot(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public static void SetStoryFlag(string flagKey, bool value)
    {
        var data = LoadSlotData(ActiveSlotIndex) ?? new SaveSlotData { slotIndex = ActiveSlotIndex };
        data.storyFlags[flagKey] = value;
        data.savedAt = DateTime.Now.ToString("MMM dd, yyyy • HH:mm");
        SaveToSlot(ActiveSlotIndex, data);
    }

    public static bool GetStoryFlag(string flagKey)
    {
        var data = LoadSlotData(ActiveSlotIndex);
        return data != null && data.storyFlags != null && data.storyFlags.TryGetValue(flagKey, out bool val) && val;
    }

    public static void AutoSaveCurrentScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || sceneName == "MainMenu" || sceneName == "GameOver") return;

        var existing = LoadSlotData(ActiveSlotIndex);
        var data = existing ?? new SaveSlotData { slotIndex = ActiveSlotIndex };
        data.sceneName = sceneName;
        data.chapterTitle = GetChapterTitleForScene(sceneName);
        data.journalExcerpt = GetExcerptForScene(sceneName);
        data.savedAt = DateTime.Now.ToString("MMM dd, yyyy • HH:mm");
        data.playerHp = PlayerHealth.Instance != null ? PlayerHealth.Instance.MaxHealth : 100;
        data.playerMaxHp = PlayerHealth.Instance != null ? PlayerHealth.Instance.MaxHealth : 100;

        if (PlayerController.Instance != null)
        {
            data.playerPosX = PlayerController.Instance.transform.position.x;
            data.playerPosY = PlayerController.Instance.transform.position.y;
        }

        if (InventoryUI.Instance != null)
        {
            data.unlockedWeapons = InventoryUI.Instance.GetUnlockedWeaponNames();
            data.questItems = InventoryUI.Instance.GetQuestItemNames();
            data.hasDawnshard = data.questItems.Contains(Place2GameFlow.CrystalName);
        }

        SaveToSlot(ActiveSlotIndex, data);
    }

    public static void StartNewGame(int slotIndex = 1)
    {
        ActiveSlotIndex = Mathf.Clamp(slotIndex, 1, MaxSlots);
        var fresh = new SaveSlotData
        {
            slotIndex = ActiveSlotIndex,
            sceneName = "Place 1",
            chapterTitle = GetChapterTitleForScene("Place 1"),
            journalExcerpt = GetExcerptForScene("Place 1"),
            savedAt = DateTime.Now.ToString("MMM dd, yyyy • HH:mm"),
            playerHp = 100,
            playerMaxHp = 100,
            hasDawnshard = false
        };
        SaveToSlot(ActiveSlotIndex, fresh);
        SceneManager.LoadScene("Place 1");
    }

    public static void LoadSaveAndPlay(int slotIndex)
    {
        var data = LoadSlotData(slotIndex);
        if (data == null || string.IsNullOrEmpty(data.sceneName)) return;
        ActiveSlotIndex = slotIndex;
        SceneManager.LoadScene(data.sceneName);
    }

    public static string GetChapterTitleForScene(string sceneName)
    {
        switch (sceneName)
        {
            case "Place 1": return "Ch. I — Vaelwood Clearing";
            case "Place 2": return "Ch. II — Briar-Rest Village";
            case "the holy knights": return "Ch. III — The Holy Knights";
            default: return $"Chapter — {sceneName}";
        }
    }

    public static string GetExcerptForScene(string sceneName)
    {
        switch (sceneName)
        {
            case "Place 1": return "The canopy burned. A lone blade gleams ahead in the grass.";
            case "Place 2": return "Corrupted boars tear through Briar-Rest as villagers scatter.";
            case "the holy knights": return "A Kingdom vanguard camps at the edge of the Weeping Mire.";
            default: return "Continuing Vael's journey through the corrupted woods.";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterAutoSaveHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedAutoSave;
        SceneManager.sceneLoaded += OnSceneLoadedAutoSave;
    }

    private static void OnSceneLoadedAutoSave(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Place 1" || scene.name == "Place 2" || scene.name == "the holy knights")
        {
            AutoSaveCurrentScene(scene.name);
        }
    }
}
