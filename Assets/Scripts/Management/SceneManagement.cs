using UnityEngine;

public class SceneManagement : Singleton<SceneManagement>
{
    public static string PendingTransitionName { get; private set; }
    public string SceneTransitionName { get; private set; }

    public void SetTransitionName(string sceneTransitionName)
    {
        SceneTransitionName = sceneTransitionName;
        PendingTransitionName = sceneTransitionName;
    }

    public static void SetPendingTransition(string sceneTransitionName)
    {
        PendingTransitionName = sceneTransitionName;
        if (Instance != null)
        {
            Instance.SceneTransitionName = sceneTransitionName;
        }
    }

    public static string GetPendingTransition()
    {
        if (Instance != null && !string.IsNullOrEmpty(Instance.SceneTransitionName))
            return Instance.SceneTransitionName;
        return PendingTransitionName;
    }

    public static void ClearPendingTransition()
    {
        PendingTransitionName = null;
        if (Instance != null)
            Instance.SceneTransitionName = null;
    }
}

