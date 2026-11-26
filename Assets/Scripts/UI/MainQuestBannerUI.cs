using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Genshin Impact / Wuthering Waves-inspired cinematic Main Story Quest notification banner.
/// Non-blocking ScreenSpaceOverlay banner with expanding golden filigree rules, center diamond emblem,
/// subtle dark horizontal gradient band, smooth fade/slide-in, hold, and graceful dissolve.
/// Usage: MainQuestBannerUI.Show("ACT II", "Blinding Verdict", "Venture into the Weeping Mire ahead");
/// </summary>
public class MainQuestBannerUI : MonoBehaviour
{
    private static MainQuestBannerUI instance;
    private static Sprite cachedGradientSprite;
    private static Sprite cachedDiamondSprite;

    private Coroutine activeRoutine;

    public static void Show(string actLabel, string questTitle, string subtitle = "", float holdDuration = 3.2f, bool isCompleted = false)
    {
        if (instance == null)
        {
            var go = new GameObject("MainQuestBannerUI");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MainQuestBannerUI>();
        }

        if (instance.activeRoutine != null)
        {
            instance.StopCoroutine(instance.activeRoutine);
        }
        instance.activeRoutine = instance.StartCoroutine(instance.PlayBannerRoutine(actLabel, questTitle, subtitle, holdDuration, isCompleted));
    }

    private IEnumerator PlayBannerRoutine(string actLabel, string questTitle, string subtitle, float holdDuration, bool isCompleted)
    {
        // Clean up any previous banner canvas
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        // Dedicated non-blocking overlay Canvas
        var canvasGo = new GameObject("MainQuestBannerCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 520;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Root container in upper-center of viewport (Genshin / WuWa quest banner placement)
        var rootGo = new GameObject("BannerRoot", typeof(RectTransform), typeof(CanvasGroup));
        rootGo.transform.SetParent(canvasGo.transform, false);
        var rootRt = rootGo.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0.74f);
        rootRt.anchorMax = new Vector2(0.5f, 0.74f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.sizeDelta = new Vector2(960f, 210f);
        Vector2 restingPos = Vector2.zero;
        rootRt.anchoredPosition = restingPos + new Vector2(0f, -18f);

        var cg = rootGo.GetComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        // 1. Soft horizontal dark vignette band (fades smoothly to transparent at left/right edges)
        var bandGo = new GameObject("VignetteBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bandGo.transform.SetParent(rootGo.transform, false);
        var bandRt = bandGo.GetComponent<RectTransform>();
        bandRt.anchorMin = Vector2.zero;
        bandRt.anchorMax = Vector2.one;
        bandRt.offsetMin = Vector2.zero;
        bandRt.offsetMax = Vector2.zero;
        var bandImg = bandGo.GetComponent<Image>();
        bandImg.sprite = GetHorizontalVignetteSprite();
        bandImg.color = new Color(0.04f, 0.05f, 0.07f, 0.76f);
        bandImg.raycastTarget = false;

        Color goldBright = isCompleted ? new Color(0.58f, 0.96f, 0.72f, 1f) : new Color(0.97f, 0.84f, 0.48f, 1f);
        Color goldSoft = isCompleted ? new Color(0.46f, 0.86f, 0.64f, 0.88f) : new Color(0.86f, 0.70f, 0.36f, 0.88f);
        Color ivoryWhite = new Color(0.98f, 0.96f, 0.91f, 1f);
        Color subtitleCol = new Color(0.82f, 0.80f, 0.74f, 0.92f);

        Sprite whiteSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f));

        // 2. Top kicker: "MAIN QUEST • ACT I" or "QUEST COMPLETED • ACT I"
        string prefix = isCompleted ? "QUEST COMPLETED" : "MAIN QUEST";
        string kickerStr = string.IsNullOrEmpty(actLabel) ? prefix : $"{prefix}  •  {actLabel.ToUpperInvariant()}";
        var kickerTmp = CreateBannerText(rootGo.transform, "KickerText", kickerStr, 22f, goldBright, FontStyles.Bold);
        kickerTmp.characterSpacing = 10f;
        kickerTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        kickerTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        kickerTmp.rectTransform.sizeDelta = new Vector2(820f, 34f);
        kickerTmp.rectTransform.anchoredPosition = new Vector2(0f, 62f);

        // 3. Top expanding golden filigree line + center diamond emblem
        var topLineLeft = CreateRuleLine(rootGo.transform, "TopRuleLeft", whiteSp, goldSoft, new Vector2(1f, 0.5f), new Vector2(-18f, 34f));
        var topLineRight = CreateRuleLine(rootGo.transform, "TopRuleRight", whiteSp, goldSoft, new Vector2(0f, 0.5f), new Vector2(18f, 34f));

        var diamondGo = new GameObject("CenterDiamond", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        diamondGo.transform.SetParent(rootGo.transform, false);
        var dRt = diamondGo.GetComponent<RectTransform>();
        dRt.anchorMin = new Vector2(0.5f, 0.5f);
        dRt.anchorMax = new Vector2(0.5f, 0.5f);
        dRt.anchoredPosition = new Vector2(0f, 34f);
        dRt.sizeDelta = new Vector2(16f, 16f);
        var dImg = diamondGo.GetComponent<Image>();
        dImg.sprite = GetDiamondSprite();
        dImg.color = goldBright;
        dImg.raycastTarget = false;

        // 4. Grand Main Title: "Blinding Verdict"
        var titleTmp = CreateBannerText(rootGo.transform, "QuestTitleText", questTitle, 52f, ivoryWhite, FontStyles.Bold);
        titleTmp.characterSpacing = 4f;
        titleTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        titleTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        titleTmp.rectTransform.sizeDelta = new Vector2(900f, 68f);
        titleTmp.rectTransform.anchoredPosition = new Vector2(0f, -6f);
        var titleShadow = titleTmp.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        titleShadow.effectDistance = new Vector2(2f, -3f);

        // 5. Bottom thin golden filigree line
        var botLineLeft = CreateRuleLine(rootGo.transform, "BotRuleLeft", whiteSp, new Color(goldSoft.r, goldSoft.g, goldSoft.b, 0.65f), new Vector2(1f, 0.5f), new Vector2(-8f, -46f));
        var botLineRight = CreateRuleLine(rootGo.transform, "BotRuleRight", whiteSp, new Color(goldSoft.r, goldSoft.g, goldSoft.b, 0.65f), new Vector2(0f, 0.5f), new Vector2(8f, -46f));

        // 6. Optional subtitle below lower rule
        if (!string.IsNullOrEmpty(subtitle))
        {
            var subTmp = CreateBannerText(rootGo.transform, "SubtitleText", subtitle, 21f, subtitleCol, FontStyles.Italic);
            subTmp.characterSpacing = 2f;
            subTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            subTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            subTmp.rectTransform.sizeDelta = new Vector2(820f, 32f);
            subTmp.rectTransform.anchoredPosition = new Vector2(0f, -72f);
        }

        // --- ANIMATION: Smooth Fade-In + Expanding Filigree Lines + Subtle Letter-Spacing Ease ---
        float inDur = 0.65f;
        float t = 0f;
        while (t < inDur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / inDur);
            float ease = 1f - (1f - p) * (1f - p) * (1f - p);

            cg.alpha = ease;
            rootRt.anchoredPosition = Vector2.Lerp(restingPos + new Vector2(0f, -18f), restingPos, ease);
            titleTmp.characterSpacing = Mathf.Lerp(14f, 4f, ease);

            float topWidth = Mathf.Lerp(0f, 260f, ease);
            topLineLeft.sizeDelta = new Vector2(topWidth, 2.5f);
            topLineRight.sizeDelta = new Vector2(topWidth, 2.5f);

            float botWidth = Mathf.Lerp(0f, 195f, ease);
            botLineLeft.sizeDelta = new Vector2(botWidth, 1.5f);
            botLineRight.sizeDelta = new Vector2(botWidth, 1.5f);

            dRt.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, ease);
            yield return null;
        }

        cg.alpha = 1f;
        rootRt.anchoredPosition = restingPos;
        titleTmp.characterSpacing = 4f;

        // --- HOLD with gentle golden diamond pulse ---
        float holdT = 0f;
        while (holdT < holdDuration)
        {
            holdT += Time.unscaledDeltaTime;
            float pulse = 1f + 0.12f * Mathf.Sin(holdT * 3.8f);
            dRt.localScale = Vector3.one * pulse;
            yield return null;
        }

        // --- GRACEFUL DISSOLVE UPWARD ---
        float outDur = 0.75f;
        t = 0f;
        while (t < outDur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / outDur);
            float ease = p * p;

            cg.alpha = 1f - ease;
            rootRt.anchoredPosition = Vector2.Lerp(restingPos, restingPos + new Vector2(0f, 16f), ease);
            titleTmp.characterSpacing = Mathf.Lerp(4f, 9f, ease);
            yield return null;
        }

        if (canvasGo != null) Destroy(canvasGo);
        activeRoutine = null;
    }

    private static TMP_Text CreateBannerText(Transform parent, string name, string text, float fontSize, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static RectTransform CreateRuleLine(Transform parent, string name, Sprite whiteSp, Color color, Vector2 pivot, Vector2 anchoredPos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(0f, 2f);
        var img = go.GetComponent<Image>();
        img.sprite = whiteSp;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static Sprite GetHorizontalVignetteSprite()
    {
        if (cachedGradientSprite != null) return cachedGradientSprite;
        const int w = 128, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs((y / (float)(h - 1)) - 0.5f) * 2f; // 0 center -> 1 edge
            float vy = Mathf.Clamp01(1f - Mathf.Pow(ny, 2.2f));
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs((x / (float)(w - 1)) - 0.5f) * 2f;
                float vx = Mathf.Clamp01(1f - Mathf.Pow(nx, 1.8f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, vx * vy));
            }
        }
        tex.Apply();
        cachedGradientSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        return cachedGradientSprite;
    }

    private static Sprite GetDiamondSprite()
    {
        if (cachedDiamondSprite != null) return cachedDiamondSprite;
        const int size = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half;
                float a = Mathf.Clamp01((1f - d) * 4f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedDiamondSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedDiamondSprite;
    }
}
