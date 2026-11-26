using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Custom pixel-art Wood-and-Gold Mission Tracker HUD matching QUESTY's hotbar & skill HUD aesthetic.
/// Uses a 9-sliced pixel-art wooden frame + pixel-art golden diamond icon + Gixel pixel font.
/// </summary>
public class MissionTrackerHUD : MonoBehaviour
{
    private static MissionTrackerHUD instance;

    private CanvasGroup panelCg;
    private RectTransform cardRt;
    private Image flashOverlayImg;
    private TMP_Text titleText;
    private TMP_Text descText;
    private Coroutine pulseRoutine;
    private string lastTitle = "";
    private string lastDesc = "";

    private static MissionTrackerHUD EnsureInstance()
    {
        if (instance == null)
        {
            var go = new GameObject("MissionTrackerHUD");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MissionTrackerHUD>();
            instance.BuildUI();
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
        }
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu" || scene.name == "GameOver" || scene.name == "GameWin" || scene.name == "GameWinHidden")
        {
            Hide();
        }
    }

    public static void SetMission(string missionTitle, string missionDescription)
    {
        var hud = EnsureInstance();
        hud.ApplyMission(missionTitle, missionDescription);
    }

    public static void Hide()
    {
        if (instance != null && instance.panelCg != null)
        {
            instance.panelCg.alpha = 0f;
            instance.panelCg.gameObject.SetActive(false);
        }
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("MissionTrackerCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite frameSprite = Resources.Load<Sprite>("UI/QuestTrackerFrame_PixelArt");
        Sprite diamondSprite = Resources.Load<Sprite>("UI/QuestDiamondIcon_PixelArt");
        TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("UI/Gixel SDF");
        Sprite whiteSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f));

        // Top-left pixel-art wooden quest plaque positioned cleanly below the HP bar & Stamina pips
        var cardGo = new GameObject("MissionCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        cardGo.transform.SetParent(canvasGo.transform, false);
        cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0f, 1f);
        cardRt.anchorMax = new Vector2(0f, 1f);
        cardRt.pivot = new Vector2(0f, 1f);
        cardRt.anchoredPosition = new Vector2(24f, -196f);
        cardRt.sizeDelta = new Vector2(440f, 114f);

        var cardImg = cardGo.GetComponent<Image>();
        if (frameSprite != null)
        {
            cardImg.sprite = frameSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 2.0f;
            cardImg.color = Color.white;
        }
        else
        {
            cardImg.sprite = whiteSp;
            cardImg.color = new Color32(34, 24, 20, 232);
        }
        cardImg.raycastTarget = false;

        panelCg = cardGo.GetComponent<CanvasGroup>();
        panelCg.blocksRaycasts = false;
        panelCg.interactable = false;

        // Subtle golden update pulse overlay
        var flashGo = new GameObject("UpdateFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        flashGo.transform.SetParent(cardGo.transform, false);
        var frt = flashGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(8f, 8f);
        frt.offsetMax = new Vector2(-8f, -8f);
        flashOverlayImg = flashGo.GetComponent<Image>();
        flashOverlayImg.sprite = whiteSp;
        flashOverlayImg.color = new Color(1f, 0.88f, 0.48f, 0f);
        flashOverlayImg.raycastTarget = false;

        // Pixel-art golden diamond icon (inside the inner frame with clean padding)
        var iconGo = new GameObject("QuestDiamondIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(cardGo.transform, false);
        var irt = iconGo.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 1f);
        irt.anchorMax = new Vector2(0f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.anchoredPosition = new Vector2(22f, -21f);
        irt.sizeDelta = new Vector2(18f, 18f);
        var iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = diamondSprite != null ? diamondSprite : whiteSp;
        iconImg.preserveAspect = true;
        iconImg.color = Color.white;
        iconImg.raycastTarget = false;

        // Mission Title
        var titleGo = new GameObject("MissionTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(cardGo.transform, false);
        var trt = titleGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(48f, -16f);
        trt.sizeDelta = new Vector2(-68f, 28f);
        titleText = titleGo.GetComponent<TextMeshProUGUI>();
        if (pixelFont != null) titleText.font = pixelFont;
        titleText.fontSize = 17f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color32(252, 212, 92, 255);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.raycastTarget = false;
        var tShadow = titleGo.AddComponent<Shadow>();
        tShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        tShadow.effectDistance = new Vector2(1.5f, -1.5f);

        // Mission Description
        var descGo = new GameObject("MissionDesc", typeof(RectTransform), typeof(TextMeshProUGUI));
        descGo.transform.SetParent(cardGo.transform, false);
        var drt = descGo.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0f, 0f);
        drt.anchorMax = new Vector2(1f, 1f);
        drt.pivot = new Vector2(0f, 1f);
        drt.anchoredPosition = new Vector2(24f, -48f);
        drt.sizeDelta = new Vector2(-46f, -64f);
        descText = descGo.GetComponent<TextMeshProUGUI>();
        if (pixelFont != null) descText.font = pixelFont;
        descText.fontSize = 15f;
        descText.color = new Color32(246, 240, 224, 255);
        descText.alignment = TextAlignmentOptions.TopLeft;
        descText.textWrappingMode = TextWrappingModes.Normal;
        descText.raycastTarget = false;
        var dShadow = descGo.AddComponent<Shadow>();
        dShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        dShadow.effectDistance = new Vector2(1.2f, -1.2f);

        cardGo.SetActive(false);
    }

    private void ApplyMission(string title, string desc)
    {
        if (panelCg == null) BuildUI();

        bool changed = (title != lastTitle) || (desc != lastDesc);
        lastTitle = title;
        lastDesc = desc;

        panelCg.gameObject.SetActive(true);
        panelCg.alpha = 1f;
        if (titleText != null) titleText.text = title;
        if (descText != null) descText.text = desc;

        if (changed)
        {
            if (pulseRoutine != null) StopCoroutine(pulseRoutine);
            pulseRoutine = StartCoroutine(PulseUpdateRoutine());
        }
    }

    private IEnumerator PulseUpdateRoutine()
    {
        Vector2 basePos = new Vector2(24f, -196f);
        float dur = 0.42f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = 1f - (1f - p) * (1f - p);
            if (cardRt != null)
                cardRt.anchoredPosition = Vector2.Lerp(basePos + new Vector2(-12f, 0f), basePos, ease);
            if (flashOverlayImg != null)
                flashOverlayImg.color = new Color(1f, 0.88f, 0.48f, (1f - p) * 0.30f);
            yield return null;
        }
        if (cardRt != null) cardRt.anchoredPosition = basePos;
        if (flashOverlayImg != null) flashOverlayImg.color = new Color(1f, 0.88f, 0.48f, 0f);
        pulseRoutine = null;
    }
}
