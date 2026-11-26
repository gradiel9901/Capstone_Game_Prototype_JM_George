using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class AreaExit : MonoBehaviour
{
    [Header("Settings")]
#if UNITY_EDITOR
    [Tooltip("Drag & drop Scene assets here — their names automatically sync to Scene To Load for builds.")]
    [SerializeField] private SceneAsset[] sceneAssets;
#endif
    [SerializeField] private string[] sceneToLoad;
    [SerializeField] private string sceneTransitionName;
    [SerializeField] private float waitToLoadTime = 0.65f;

    private bool isTransitioning = false;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (sceneAssets != null && sceneAssets.Length > 0)
        {
            bool hasAny = false;
            for (int i = 0; i < sceneAssets.Length; i++)
            {
                if (sceneAssets[i] != null) { hasAny = true; break; }
            }

            if (hasAny)
            {
                sceneToLoad = new string[sceneAssets.Length];
                for (int i = 0; i < sceneAssets.Length; i++)
                {
                    sceneToLoad[i] = sceneAssets[i] != null ? sceneAssets[i].name : "";
                }
            }
        }
    }
#endif

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTransitioning) return;
        var player = other.GetComponent<PlayerController>();
        if (player == null) return;

        // Strictly guard against leaving before completing area quests
        if (!CanLeaveCurrentArea())
        {
            Debug.LogWarning("[AreaExit] Player cannot exit area yet: Incomplete quests for this zone!");
            return;
        }

        string targetScene = ResolveTargetScene();
        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogError("[AreaExit] No valid target scene configured in 'sceneToLoad'!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"[AreaExit] Scene '{targetScene}' is not in Build Settings! Aborting transition to prevent black screen.");
            return;
        }

        isTransitioning = true;
        Time.timeScale = 1f;
        player.DisableMovement();

        SceneManagement.SetPendingTransition(sceneTransitionName);
        if (UIFade.Instance != null)
            UIFade.Instance.FadeToBlack();

        StartCoroutine(LoadSceneRoutine(targetScene));
    }

    private string ResolveTargetScene()
    {
        if (sceneToLoad == null || sceneToLoad.Length == 0) return null;

        if (EconomyManager.Instance != null && EconomyManager.Instance.currentGold >= 10 && sceneToLoad.Length > 1)
        {
            if (!string.IsNullOrEmpty(sceneToLoad[1]))
                return sceneToLoad[1];
        }

        return sceneToLoad[0];
    }

    private bool CanLeaveCurrentArea()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName.Equals("Tutorial", System.StringComparison.OrdinalIgnoreCase))
        {
            if (QuestManager.Instance != null)
            {
                return QuestManager.Instance.IsQuestCompleted("TUT_01") && QuestManager.Instance.IsQuestCompleted("TUT_02");
            }
            if (GameManager.Instance != null)
            {
                return GameManager.Instance.IsQuestCompletedFrom("Warrior") && GameManager.Instance.HasTalkedTo("Elf");
            }
            return false;
        }
        else if (sceneName.Equals("Scene1", System.StringComparison.OrdinalIgnoreCase))
        {
            if (QuestManager.Instance != null)
                return QuestManager.Instance.IsQuestCompleted("SC1_01");
        }
        else if (sceneName.Equals("Scene2", System.StringComparison.OrdinalIgnoreCase))
        {
            if (QuestManager.Instance != null)
                return QuestManager.Instance.IsQuestCompleted("SC2_01") && QuestManager.Instance.IsQuestCompleted("SC2_02");
        }
        else if (sceneName.Equals("Scene3", System.StringComparison.OrdinalIgnoreCase))
        {
            if (QuestManager.Instance != null)
                return QuestManager.Instance.IsQuestCompleted("SC3_01") && QuestManager.Instance.IsQuestCompleted("SC3_02");
        }

        return true;
    }

    private IEnumerator LoadSceneRoutine(string targetScene)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.15f, waitToLoadTime));

        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
        if (op == null)
        {
            Debug.LogError($"[AreaExit] Failed to start loading scene '{targetScene}'. Restoring screen.");
            isTransitioning = false;
            if (UIFade.Instance != null) UIFade.Instance.FadeToClear();
            if (PlayerController.Instance != null) PlayerController.Instance.EnableMovement();
            yield break;
        }

        while (!op.isDone)
        {
            yield return null;
        }
    }
}