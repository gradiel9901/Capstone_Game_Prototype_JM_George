using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[CustomEditor(typeof(PlayerManager))]
public class PlayerManagerEditor : Editor
{
    private static readonly (string asset, string display, string rarity, Color col, int salvage, bool hotbar)[] AllWeaponDefs =
    {
        ("Sword",          "Iron Sword",           "Basic",     new Color(0.84f, 0.87f, 0.94f, 1f), 15,  true),
        ("EpicSword",      "Crimson Edge",         "Epic",      new Color(0.75f, 0.38f, 1.00f, 1f), 45,  false),
        ("LegendarySword", "Seraphic Greatsword",  "Legendary", new Color(1.00f, 0.78f, 0.22f, 1f), 100, true),
        ("Bow",            "Hunter's Bow",         "Basic",     new Color(0.84f, 0.87f, 0.94f, 1f), 15,  true),
        ("EpicBow",        "Demon Hunter Bow",     "Epic",      new Color(0.75f, 0.38f, 1.00f, 1f), 45,  false),
        ("LegendaryBow",   "Blood-Soaked Twinbow", "Legendary", new Color(1.00f, 0.78f, 0.22f, 1f), 100, true),
        ("Staff",          "Apprentice Staff",     "Basic",     new Color(0.84f, 0.87f, 0.94f, 1f), 15,  false),
        ("EpicStaff",      "Astral Extinction",    "Epic",      new Color(0.75f, 0.38f, 1.00f, 1f), 45,  false),
        ("LegendaryStaff", "Lich's Grimoire",      "Legendary", new Color(1.00f, 0.78f, 0.22f, 1f), 100, true),
    };

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var mgr = (PlayerManager)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Quick Testing & Build-Prep Actions", EditorStyles.boldLabel);

        if (Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Play Mode Active — buttons modify your live inventory immediately.", MessageType.Info);

            if (GUILayout.Button("Apply Custom Test Loadout (Weapons + Quest Items)", GUILayout.Height(28)))
                mgr.ApplyTestLoadout();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Give Test Weapons", GUILayout.Height(26)))
                mgr.GiveAllTestWeapons();
            if (GUILayout.Button("Give Test Quest Items", GUILayout.Height(26)))
                mgr.GiveAllTestQuestItems();
            EditorGUILayout.EndHorizontal();

            GUI.backgroundColor = new Color(1f, 0.55f, 0.55f);
            if (GUILayout.Button("Reset Live Inventory (Clear All)", GUILayout.Height(28)))
                mgr.ResetInventoryRuntime();
            GUI.backgroundColor = Color.white;
        }
        else
        {
            EditorGUILayout.HelpBox("Edit Mode — use these buttons to populate test items or wipe inventory clean before building a standalone.", MessageType.Info);

            if (GUILayout.Button("Auto-Fill Test Lists (All 9 Weapons + Kael's Dawnshard)", GUILayout.Height(26)))
            {
                PopulateTestListsOnManager(mgr);
            }

            if (GUILayout.Button("Apply Test Loadout to Scene & UICanvas Prefab", GUILayout.Height(28)))
            {
                ApplyLoadoutInEditMode(mgr);
            }

            EditorGUILayout.Space(4);
            GUI.backgroundColor = new Color(1f, 0.55f, 0.55f);
            if (GUILayout.Button("Reset Inventory for Standalone Build (Clear Scene & UICanvas)", GUILayout.Height(30)))
            {
                ResetInventoryInEditMode();
            }
            GUI.backgroundColor = Color.white;
        }
    }

    public static void PopulateTestListsOnManager(PlayerManager mgr)
    {
        var so = new SerializedObject(mgr);
        var wProp = so.FindProperty("testWeapons");
        wProp.arraySize = AllWeaponDefs.Length;
        for (int i = 0; i < AllWeaponDefs.Length; i++)
        {
            var def = AllWeaponDefs[i];
            var elem = wProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("weaponInfo").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<WeaponInfo>($"Assets/Scriptable Objects/{def.asset}.asset");
            elem.FindPropertyRelative("icon").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/UI/{def.asset}.png");
            elem.FindPropertyRelative("equipToHotbar").boolValue = def.hotbar;
        }

        var qProp = so.FindProperty("testQuestItems");
        qProp.arraySize = 1;
        var q0 = qProp.GetArrayElementAtIndex(0);
        q0.FindPropertyRelative("itemName").stringValue = Place2GameFlow.CrystalName;
        q0.FindPropertyRelative("icon").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Loots/Artifact8.png");
        q0.FindPropertyRelative("originDescription").stringValue = Place2GameFlow.CrystalOrigin;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(mgr);
    }

    private static void ApplyLoadoutInEditMode(PlayerManager mgr)
    {
        // Update UICanvas.prefab
        const string prefabPath = "Assets/Prefabs/Scene Management/UICanvas.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root != null)
        {
            try
            {
                WriteLoadoutToCanvas(root, mgr);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Update active scene's UICanvas
        var invUI = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (invUI != null)
        {
            WriteLoadoutToCanvas(invUI.transform.root.gameObject, mgr);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        Debug.Log("[PlayerManager] Applied test loadout to active scene and UICanvas.prefab.");
    }

    private static void ResetInventoryInEditMode()
    {
        const string prefabPath = "Assets/Prefabs/Scene Management/UICanvas.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root != null)
        {
            try
            {
                ClearCanvasInventory(root);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        var invUI = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (invUI != null)
        {
            ClearCanvasInventory(invUI.transform.root.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        Debug.Log("[PlayerManager] Reset inventory & hotbar to empty (ready for Standalone build)!");
    }

    private static void WriteLoadoutToCanvas(GameObject canvasRoot, PlayerManager mgr)
    {
        ClearCanvasInventory(canvasRoot);

        var invUI = canvasRoot.GetComponentInChildren<InventoryUI>(true);
        if (invUI != null)
        {
            var so = new SerializedObject(invUI);
            var slotsProp = so.FindProperty("slots");
            slotsProp.arraySize = 15;
            for (int i = 0; i < 15 && i < mgr.TestWeapons.Count; i++)
            {
                var w = mgr.TestWeapons[i];
                if (w == null || w.weaponInfo == null) continue;
                var elem = slotsProp.GetArrayElementAtIndex(i);
                var def = FindDef(w.weaponInfo.name);
                elem.FindPropertyRelative("displayName").stringValue = def.display;
                elem.FindPropertyRelative("rarityLabel").stringValue = def.rarity;
                elem.FindPropertyRelative("rarityColor").colorValue = def.col;
                elem.FindPropertyRelative("salvageValue").intValue = def.salvage;
                elem.FindPropertyRelative("weaponInfo").objectReferenceValue = w.weaponInfo;
                elem.FindPropertyRelative("icon").objectReferenceValue = w.icon;
            }

            var qProp = so.FindProperty("questItems");
            qProp.arraySize = mgr.TestQuestItems.Count;
            for (int i = 0; i < mgr.TestQuestItems.Count; i++)
            {
                var q = mgr.TestQuestItems[i];
                var elem = qProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("displayName").stringValue = q.itemName;
                elem.FindPropertyRelative("rarityLabel").stringValue = "Quest Item";
                elem.FindPropertyRelative("rarityColor").colorValue = new Color(0.38f, 0.88f, 1.0f, 1f);
                elem.FindPropertyRelative("originDescription").stringValue = q.originDescription;
                elem.FindPropertyRelative("icon").objectReferenceValue = q.icon;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(invUI);
        }

        var activeInv = canvasRoot.GetComponentInChildren<ActiveInventory>(true);
        if (activeInv != null)
        {
            int hotbarIdx = 0;
            foreach (var w in mgr.TestWeapons)
            {
                if (w == null || w.weaponInfo == null || !w.equipToHotbar) continue;
                if (hotbarIdx >= activeInv.transform.childCount) break;
                var slotTf = activeInv.transform.GetChild(hotbarIdx);
                var slot = slotTf.GetComponentInChildren<InventorySlot>(true);
                if (slot != null)
                {
                    var so = new SerializedObject(slot);
                    so.FindProperty("weaponInfo").objectReferenceValue = w.weaponInfo;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(slot);
                }
                var itemTf = slotTf.Find("Item");
                if (itemTf != null)
                {
                    itemTf.gameObject.SetActive(true);
                    var img = itemTf.GetComponent<Image>();
                    if (img != null) { img.sprite = w.icon; img.preserveAspect = true; img.color = Color.white; }
                }
                hotbarIdx++;
            }
        }
    }

    private static void ClearCanvasInventory(GameObject canvasRoot)
    {
        var activeInv = canvasRoot.GetComponentInChildren<ActiveInventory>(true);
        if (activeInv != null)
        {
            for (int i = 0; i < activeInv.transform.childCount; i++)
            {
                var slotTf = activeInv.transform.GetChild(i);
                var slot = slotTf.GetComponentInChildren<InventorySlot>(true);
                if (slot != null)
                {
                    var so = new SerializedObject(slot);
                    so.FindProperty("weaponInfo").objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(slot);
                }
                var itemTf = slotTf.Find("Item");
                if (itemTf != null)
                {
                    itemTf.gameObject.SetActive(false);
                    var img = itemTf.GetComponent<Image>();
                    if (img != null) img.sprite = null;
                }
            }
        }

        var invUI = canvasRoot.GetComponentInChildren<InventoryUI>(true);
        if (invUI != null)
        {
            var so = new SerializedObject(invUI);
            so.FindProperty("slots")?.ClearArray();
            so.FindProperty("questItems")?.ClearArray();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(invUI);
        }
    }

    private static (string asset, string display, string rarity, Color col, int salvage, bool hotbar) FindDef(string assetName)
    {
        foreach (var d in AllWeaponDefs)
            if (d.asset == assetName) return d;
        return (assetName, assetName, "Basic", Color.white, 15, false);
    }
}
