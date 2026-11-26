using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AreaExit))]
public class AreaExitEditor : Editor
{
    private SerializedProperty sceneAssetsProp;
    private SerializedProperty sceneToLoadProp;
    private SerializedProperty sceneTransitionNameProp;
    private SerializedProperty waitToLoadTimeProp;

    private void OnEnable()
    {
        sceneAssetsProp = serializedObject.FindProperty("sceneAssets");
        sceneToLoadProp = serializedObject.FindProperty("sceneToLoad");
        sceneTransitionNameProp = serializedObject.FindProperty("sceneTransitionName");
        waitToLoadTimeProp = serializedObject.FindProperty("waitToLoadTime");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Portal Destination (Drag & Drop Scenes)", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(sceneAssetsProp, new GUIContent("Scene(s) To Load"), true);

        // Sync dragged SceneAssets -> string[] sceneToLoad immediately
        if (sceneAssetsProp != null && sceneAssetsProp.arraySize > 0)
        {
            bool hasAny = false;
            for (int i = 0; i < sceneAssetsProp.arraySize; i++)
            {
                if (sceneAssetsProp.GetArrayElementAtIndex(i).objectReferenceValue != null)
                {
                    hasAny = true;
                    break;
                }
            }

            if (hasAny)
            {
                sceneToLoadProp.arraySize = sceneAssetsProp.arraySize;
                for (int i = 0; i < sceneAssetsProp.arraySize; i++)
                {
                    var asset = sceneAssetsProp.GetArrayElementAtIndex(i).objectReferenceValue as SceneAsset;
                    sceneToLoadProp.GetArrayElementAtIndex(i).stringValue = asset != null ? asset.name : "";

                    // Check if scene is in Build Settings and offer 1-click Add button
                    if (asset != null)
                    {
                        string path = AssetDatabase.GetAssetPath(asset);
                        if (!IsInBuildSettings(path))
                        {
                            EditorGUILayout.HelpBox($"'{asset.name}' is not in Build Settings yet!", MessageType.Warning);
                            if (GUILayout.Button($"Add '{asset.name}' to Build Settings"))
                            {
                                AddToBuildSettings(path);
                            }
                        }
                    }
                }
            }
        }

        // Show synced scene names read-only (or editable if no SceneAsset is dragged yet)
        using (new EditorGUI.DisabledScope(sceneAssetsProp != null && sceneAssetsProp.arraySize > 0))
        {
            EditorGUILayout.PropertyField(sceneToLoadProp, new GUIContent("Synced Scene Names"), true);
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.PropertyField(sceneTransitionNameProp);
        EditorGUILayout.PropertyField(waitToLoadTimeProp);

        serializedObject.ApplyModifiedProperties();
    }

    private static bool IsInBuildSettings(string scenePath)
    {
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.path == scenePath && s.enabled) return true;
        }
        return false;
    }

    private static void AddToBuildSettings(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].path == scenePath)
            {
                list[i].enabled = true;
                EditorBuildSettings.scenes = list.ToArray();
                return;
            }
        }
        list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
