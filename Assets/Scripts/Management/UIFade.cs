using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIFade : Singleton<UIFade>
{
    [SerializeField] private Image fadeScreen;
    [SerializeField] private float fadeSpeed = 1.5f;

    private Coroutine fadeRoutine;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Always guarantee the screen fades back in and player regains control after any scene load
        Time.timeScale = 1f;
        if (PlayerController.Instance != null)
            PlayerController.Instance.EnableMovement();
        if (CameraController.Instance != null)
            CameraController.Instance.SetPlayerCameraFollow();

        if (fadeScreen != null && fadeScreen.color.a > 0.01f)
        {
            FadeToClear();
        }
    }

    public void FadeToBlack()
    {
        if (fadeScreen == null) return;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(1f));
    }

    public void FadeToClear()
    {
        if (fadeScreen == null) return;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(0f));
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        if (fadeScreen == null) yield break;
        fadeScreen.raycastTarget = targetAlpha > 0.5f;

        while (!Mathf.Approximately(fadeScreen.color.a, targetAlpha))
        {
            float alpha = Mathf.MoveTowards(fadeScreen.color.a, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, alpha);
            yield return null;
        }

        fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, targetAlpha);
        fadeScreen.raycastTarget = targetAlpha > 0.5f;
        fadeRoutine = null;
    }
}
