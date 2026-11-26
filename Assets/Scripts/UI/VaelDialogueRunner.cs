using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class VaelDialogueRunner : MonoBehaviour
{
    public static VaelDialogueRunner Instance { get; private set; }
    public static bool IsDialogueOpen => Instance != null && Instance.isOpen;

    [Header("Portrait Animation (Vael Idle)")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private float portraitFps = 6f;

    [Header("UI References (Auto-created on active UICanvas)")]
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private Image characterArtImage;
    [SerializeField] private TMP_Text characterNameText;
    [SerializeField] private TMP_Text dialogueText;

    public struct DialogueEntry
    {
        public string speakerName;
        public string line;
        public Sprite portrait; // null = animated Vael portrait
        public Color? speakerColor;
        public Action onLineShown;
    }

    private string[] currentLines;
    private DialogueEntry[] currentSequence;
    private int lineIndex;
    private bool isOpen;
    private float lineOpenTime;
    private float animTimer;
    private int animFrameIdx;
    private string currentSpeaker = "Vael";
    private Action onDialogueFinished;
    private bool useOverridePortrait = false;
    private static readonly Color DefaultSpeakerColor = new Color32(250, 212, 92, 255);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureDialoguePanel();
        if (dialogueBox != null) dialogueBox.SetActive(false);
    }

    private void EnsureDialoguePanel()
    {
        // Always prefer the surviving UICanvas (DontDestroyOnLoad from Place 1) so transitioning scenes
        // never binds to a duplicate UICanvas that Singleton<UIFade>/<InventoryUI> is about to destroy.
        Transform survivingRoot = null;
        if (InventoryUI.Instance != null) survivingRoot = InventoryUI.Instance.transform.root;
        else if (UIFade.Instance != null) survivingRoot = UIFade.Instance.transform.root;

        if (survivingRoot != null)
        {
            var survivingPanel = survivingRoot.Find("VaelDialoguePanel");
            if (survivingPanel != null)
            {
                dialogueBox = survivingPanel.gameObject;
                characterArtImage = survivingPanel.Find("PortraitBg/Portrait")?.GetComponent<Image>();
                characterNameText = survivingPanel.Find("SpeakerName")?.GetComponent<TMP_Text>();
                dialogueText = survivingPanel.Find("DialogueBody")?.GetComponent<TMP_Text>();
                return;
            }
        }

        if (dialogueBox != null && characterArtImage != null && characterNameText != null && dialogueText != null)
            return;

        // Hide any legacy Edit-Mode DialogueBox on UICanvas
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            var legacy = c.transform.Find("DialogueBox");
            if (legacy != null) legacy.gameObject.SetActive(false);
        }

        // Create a dedicated root ScreenSpaceOverlay Canvas so nothing in UICanvas can clip or hide it
        var canvasGo = new GameObject("VaelDialogueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Build clean pixel-art dialogue box positioned above the bottom hotbar
        var panelGo = new GameObject("VaelDialoguePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGo.transform.SetParent(canvasGo.transform, false);
        var prt = panelGo.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0f);
        prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 152f);
        prt.sizeDelta = new Vector2(1020f, 196f);

        var panelImg = panelGo.GetComponent<Image>();
        Sprite whiteSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f));
        panelImg.sprite = whiteSp;
        panelImg.color = new Color32(22, 18, 32, 240);

        var outline = panelGo.AddComponent<Outline>();
        outline.effectColor = new Color32(120, 74, 22, 255);
        outline.effectDistance = new Vector2(3f, -3f);

        // Portrait frame
        var portBg = new GameObject("PortraitBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        portBg.transform.SetParent(panelGo.transform, false);
        var pbrt = portBg.GetComponent<RectTransform>();
        pbrt.anchorMin = new Vector2(0f, 0.5f);
        pbrt.anchorMax = new Vector2(0f, 0.5f);
        pbrt.pivot = new Vector2(0f, 0.5f);
        pbrt.anchoredPosition = new Vector2(24f, 0f);
        pbrt.sizeDelta = new Vector2(148f, 148f);
        var pbImg = portBg.GetComponent<Image>();
        pbImg.sprite = whiteSp;
        pbImg.color = new Color32(36, 30, 50, 255);
        var pOutline = portBg.AddComponent<Outline>();
        pOutline.effectColor = new Color32(190, 123, 58, 255);
        pOutline.effectDistance = new Vector2(2f, -2f);

        var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        portGo.transform.SetParent(portBg.transform, false);
        var portRt = portGo.GetComponent<RectTransform>();
        portRt.anchorMin = Vector2.zero;
        portRt.anchorMax = Vector2.one;
        portRt.anchoredPosition = Vector2.zero;
        portRt.sizeDelta = new Vector2(-8f, -8f);
        characterArtImage = portGo.GetComponent<Image>();
        characterArtImage.preserveAspect = true;

        // Speaker name
        var nameGo = new GameObject("SpeakerName", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGo.transform.SetParent(panelGo.transform, false);
        var nrt = nameGo.GetComponent<RectTransform>();
        nrt.anchorMin = new Vector2(0f, 1f);
        nrt.anchorMax = new Vector2(1f, 1f);
        nrt.pivot = new Vector2(0f, 1f);
        nrt.anchoredPosition = new Vector2(194f, -18f);
        nrt.sizeDelta = new Vector2(-218f, 38f);
        characterNameText = nameGo.GetComponent<TextMeshProUGUI>();
        characterNameText.fontSize = 30f;
        characterNameText.fontStyle = FontStyles.Bold;
        characterNameText.color = new Color32(250, 212, 92, 255);

        // Dialogue body text
        var bodyGo = new GameObject("DialogueBody", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(panelGo.transform, false);
        var brt = bodyGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(194f, -62f);
        brt.sizeDelta = new Vector2(-222f, -96f);
        dialogueText = bodyGo.GetComponent<TextMeshProUGUI>();
        dialogueText.fontSize = 25f;
        dialogueText.color = new Color32(244, 240, 232, 255);
        dialogueText.textWrappingMode = TextWrappingModes.Normal;

        // Continue hint
        var hintGo = new GameObject("ContinueHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        hintGo.transform.SetParent(panelGo.transform, false);
        var hrt = hintGo.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(1f, 0f);
        hrt.anchorMax = new Vector2(1f, 0f);
        hrt.pivot = new Vector2(1f, 0f);
        hrt.anchoredPosition = new Vector2(-22f, 14f);
        hrt.sizeDelta = new Vector2(360f, 26f);
        var hintTmp = hintGo.GetComponent<TextMeshProUGUI>();
        hintTmp.text = "[Space / E / Click]";
        hintTmp.fontSize = 17f;
        hintTmp.alignment = TextAlignmentOptions.Right;
        hintTmp.color = new Color32(190, 184, 172, 215);

        dialogueBox = panelGo;
    }

    public void PlaySequence(DialogueEntry[] entries, Action onComplete = null)
    {
        EnsureDialoguePanel();
        if (dialogueBox == null || entries == null || entries.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        currentLines = null;
        currentSequence = entries;
        lineIndex = 0;
        onDialogueFinished = onComplete;
        isOpen = true;
        lineOpenTime = Time.unscaledTime;
        animTimer = 0f;
        animFrameIdx = 0;

        dialogueBox.SetActive(true);
        dialogueBox.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();

        if (PlayerController.Instance != null)
            PlayerController.Instance.DisableMovement();

        ShowCurrentLine();
    }

    public void PlayDialogue(string speakerName, string[] lines, Action onComplete = null, Sprite overridePortrait = null)
    {
        EnsureDialoguePanel();
        if (dialogueBox == null || lines == null || lines.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        currentSequence = null;
        currentSpeaker = string.IsNullOrEmpty(speakerName) ? "Vael" : speakerName;
        currentLines = lines;
        lineIndex = 0;
        onDialogueFinished = onComplete;
        isOpen = true;
        lineOpenTime = Time.unscaledTime;
        animTimer = 0f;
        animFrameIdx = 0;

        dialogueBox.SetActive(true);
        dialogueBox.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        if (characterNameText != null)
        {
            characterNameText.text = currentSpeaker;
            characterNameText.color = DefaultSpeakerColor;
        }
        if (characterArtImage != null)
        {
            if (overridePortrait != null)
            {
                characterArtImage.enabled = true;
                characterArtImage.preserveAspect = true;
                characterArtImage.color = Color.white;
                characterArtImage.sprite = overridePortrait;
                useOverridePortrait = true;
            }
            else
            {
                useOverridePortrait = false;
                characterArtImage.enabled = idleFrames != null && idleFrames.Length > 0;
                characterArtImage.preserveAspect = true;
                characterArtImage.color = Color.white;
                if (idleFrames != null && idleFrames.Length > 0)
                    characterArtImage.sprite = idleFrames[0];
            }
        }

        if (PlayerController.Instance != null)
            PlayerController.Instance.DisableMovement();

        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        int total = currentSequence != null ? currentSequence.Length : (currentLines != null ? currentLines.Length : 0);

        if (currentSequence != null && lineIndex < currentSequence.Length)
        {
            var entry = currentSequence[lineIndex];
            currentSpeaker = string.IsNullOrEmpty(entry.speakerName) ? "Vael" : entry.speakerName;
            if (characterNameText != null)
            {
                characterNameText.text = currentSpeaker;
                characterNameText.color = entry.speakerColor ?? DefaultSpeakerColor;
            }
            if (dialogueText != null) dialogueText.text = entry.line;

            if (characterArtImage != null)
            {
                if (entry.portrait != null)
                {
                    useOverridePortrait = true;
                    characterArtImage.enabled = true;
                    characterArtImage.preserveAspect = true;
                    characterArtImage.color = Color.white;
                    characterArtImage.sprite = entry.portrait;
                }
                else
                {
                    useOverridePortrait = false;
                    characterArtImage.enabled = idleFrames != null && idleFrames.Length > 0;
                    characterArtImage.preserveAspect = true;
                    characterArtImage.color = Color.white;
                    if (idleFrames != null && idleFrames.Length > 0)
                        characterArtImage.sprite = idleFrames[0];
                }
            }
            entry.onLineShown?.Invoke();
        }
        else if (dialogueText != null && currentLines != null && lineIndex < currentLines.Length)
        {
            dialogueText.text = currentLines[lineIndex];
        }

        if (dialogueBox != null && total > 0)
        {
            var hintTf = dialogueBox.transform.Find("ContinueHint");
            if (hintTf != null)
            {
                var hintTmp = hintTf.GetComponent<TMP_Text>();
                if (hintTmp != null)
                    hintTmp.text = $"({lineIndex + 1}/{total}) [Space / E / Click]";
            }
        }
        lineOpenTime = Time.unscaledTime;
    }

    private void Update()
    {
        if (!isOpen) return;

        // Animate Vael's idle portrait unless a custom NPC portrait is shown
        if (!useOverridePortrait && characterArtImage != null && idleFrames != null && idleFrames.Length > 1)
        {
            animTimer += Time.unscaledDeltaTime;
            float frameDur = 1f / Mathf.Max(1f, portraitFps);
            if (animTimer >= frameDur)
            {
                animTimer -= frameDur;
                animFrameIdx = (animFrameIdx + 1) % idleFrames.Length;
                characterArtImage.sprite = idleFrames[animFrameIdx];
            }
        }

        if (Time.unscaledTime - lineOpenTime < 0.18f) return;

        bool advance = false;
        var kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            advance = true;
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            advance = true;

        if (advance)
        {
            lineIndex++;
            int total = currentSequence != null ? currentSequence.Length : (currentLines != null ? currentLines.Length : 0);
            if (lineIndex < total)
            {
                ShowCurrentLine();
            }
            else
            {
                CloseDialogue();
            }
        }
    }

    private void CloseDialogue()
    {
        isOpen = false;
        if (dialogueBox != null) dialogueBox.SetActive(false);

        Time.timeScale = 1f;
        var player = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
        if (player != null)
            player.EnableMovement();

        var cb = onDialogueFinished;
        onDialogueFinished = null;
        cb?.Invoke();
    }

    private void OnDisable()
    {
        if (isOpen)
        {
            isOpen = false;
            var player = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
            if (player != null) player.EnableMovement();
        }
    }
}
