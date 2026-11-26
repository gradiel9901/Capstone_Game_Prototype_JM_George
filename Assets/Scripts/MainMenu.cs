using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("QUESTY Main Menu References")]
    [SerializeField] private TMP_FontAsset pixelFont;
    [SerializeField] private Sprite journalBookSprite;
    [SerializeField] private Sprite templeStoneButtonSprite;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button initialPlayButton;

    private Canvas rootCanvas;
    private GameObject expandedMenuPanel;
    private GameObject loadJournalPanel;
    private GameObject settingsPanel;

    // Expanded menu dynamic buttons
    private TMP_Text primaryActionLabel;
    private GameObject secondaryNewGameBtn;

    // Journal Book UI refs
    private int selectedSlot = 1;
    private readonly Button[] slotButtons = new Button[SaveSystem.MaxSlots];
    private readonly Image[] slotBgs = new Image[SaveSystem.MaxSlots];
    private readonly TMP_Text[] slotLabels = new TMP_Text[SaveSystem.MaxSlots];
    private TMP_Text detailTitleText;
    private TMP_Text detailExcerptText;
    private TMP_Text detailMetaText;
    private Button journalLoadBtn;
    private TMP_Text journalLoadBtnText;
    private Button journalDeleteBtn;

    // Settings UI refs
    private GameObject graphicsTabContent;
    private GameObject keybindsTabContent;
    private GameObject soundTabContent;
    private Image graphicsTabBg;
    private Image keybindsTabBg;
    private Image soundTabBg;

    private TMP_Text fullscreenValText;
    private TMP_Text resolutionValText;
    private TMP_Text qualityValText;
    private TMP_Text vsyncValText;

    private TMP_Text masterVolValText;
    private TMP_Text musicVolValText;
    private TMP_Text sfxVolValText;

    private string listeningKeyAction = null;
    private readonly Dictionary<string, TMP_Text> keybindValueTexts = new Dictionary<string, TMP_Text>();

    private Sprite whiteSprite;

    // Palette matching QUESTY's dark forest pixel aesthetic
    private static readonly Color ColBgDim = new Color32(6, 12, 8, 215);
    private static readonly Color ColPanelDark = new Color32(16, 26, 20, 245);
    private static readonly Color ColGoldBorder = new Color32(198, 162, 84, 255);
    private static readonly Color ColBtnIdle = new Color32(22, 38, 28, 225);
    private static readonly Color ColBtnHover = new Color32(42, 74, 50, 245);
    private static readonly Color ColTextLight = new Color32(246, 244, 232, 255);
    private static readonly Color ColTextGold = new Color32(252, 218, 108, 255);
    private static readonly Color ColInkDark = new Color32(46, 30, 18, 255);
    private static readonly Color ColInkMuted = new Color32(102, 76, 52, 255);
    private static readonly Color ColPageCardIdle = new Color32(216, 194, 152, 130);
    private static readonly Color ColPageCardSelected = new Color32(182, 138, 74, 210);

    private void Awake()
    {
        whiteSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f));
    }

    private void Start()
    {
        rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas == null) return;

        // Auto-bind title & initial PLAY button if not wired in Inspector
        if (titleText == null)
        {
            var titleTf = rootCanvas.transform.Find("Title");
            if (titleTf != null) titleText = titleTf.GetComponent<TMP_Text>();
        }
        if (initialPlayButton == null)
        {
            var btnTf = rootCanvas.transform.Find("Button");
            if (btnTf != null) initialPlayButton = btnTf.GetComponent<Button>();
        }
        if (pixelFont == null && titleText != null)
        {
            pixelFont = titleText.font;
        }

        if (titleText != null)
        {
            titleText.text = "QUESTY";
        }

        if (initialPlayButton != null)
        {
            // Replace ButtonClickedEvent so any legacy persistent Inspector OnClick (e.g. PlayGame) is completely cleared
            initialPlayButton.onClick = new Button.ButtonClickedEvent();
            initialPlayButton.onClick.AddListener(OnInitialPlayPressed);
            var txt = initialPlayButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = "PLAY";
        }

        BuildExpandedMenuPanel();
        BuildLoadJournalPanel();
        BuildSettingsPanel();

        expandedMenuPanel.SetActive(false);
        loadJournalPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // Handle keybind rebinding capture
        if (!string.IsNullOrEmpty(listeningKeyAction))
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                string cancelled = listeningKeyAction;
                listeningKeyAction = null;
                if (keybindValueTexts.TryGetValue(cancelled, out var t))
                    t.text = GameSettingsManager.GetKeybind(cancelled);
                return;
            }

            foreach (var key in kb.allKeys)
            {
                if (key != null && key.wasPressedThisFrame)
                {
                    string keyName = key.displayName;
                    if (string.IsNullOrEmpty(keyName)) keyName = key.name.ToUpperInvariant();
                    GameSettingsManager.SetKeybind(listeningKeyAction, keyName);
                    if (keybindValueTexts.TryGetValue(listeningKeyAction, out var t))
                        t.text = keyName;
                    listeningKeyAction = null;
                    return;
                }
            }
            return;
        }

        // Escape closes open sub-panels
        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (loadJournalPanel != null && loadJournalPanel.activeSelf)
                loadJournalPanel.SetActive(false);
            else if (settingsPanel != null && settingsPanel.activeSelf)
                settingsPanel.SetActive(false);
        }
    }

    // =========================================================================
    // LEGACY / PUBLIC MENU HOOKS
    // =========================================================================

    public void OnInitialPlayPressed()
    {
        if (initialPlayButton != null) initialPlayButton.gameObject.SetActive(false);
        RefreshExpandedMenuButtons();
        if (expandedMenuPanel != null) expandedMenuPanel.SetActive(true);
    }

    public void PlayTutorial() => SceneManager.LoadSceneAsync(1);
    public void ShowMenu() => SceneManager.LoadSceneAsync("MainMenu");
    public void PlayGame() => SaveSystem.StartNewGame(1);

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // =========================================================================
    // 1. EXPANDED MENU (NEW/CONTINUE, LOAD, SETTINGS, QUIT)
    // =========================================================================

    private void BuildExpandedMenuPanel()
    {
        var panelGo = new GameObject("QuestyExpandedMenu", typeof(RectTransform));
        panelGo.transform.SetParent(rootCanvas.transform, false);
        // Proportional anchors below "QUESTY" title so buttons stay compact & never clip on any Canvas resolution
        var rt = panelGo.GetComponent<RectTransform>();
        AnchorRect(rt, new Vector2(0.36f, 0.08f), new Vector2(0.64f, 0.56f));

        var vlg = panelGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        // Primary: CONTINUE (if save exists) or NEW (if no save)
        var primaryBtn = CreateMenuButton(panelGo.transform, "NEW", 18f, () =>
        {
            var recent = SaveSystem.GetMostRecentSave();
            if (recent != null) SaveSystem.LoadSaveAndPlay(recent.slotIndex);
            else SaveSystem.StartNewGame(1);
        });
        primaryActionLabel = primaryBtn.GetComponentInChildren<TMP_Text>();

        // Secondary NEW GAME button (shown only when a save exists so player can still start fresh)
        var newGameBtn = CreateMenuButton(panelGo.transform, "NEW GAME", 16f, () => SaveSystem.StartNewGame(1));
        secondaryNewGameBtn = newGameBtn.gameObject;

        // LOAD (opens pixel-art journal book)
        CreateMenuButton(panelGo.transform, "LOAD", 18f, OpenLoadJournal);

        // SETTINGS (Graphics, Keybinds, Sound)
        CreateMenuButton(panelGo.transform, "SETTINGS", 18f, OpenSettings);

        // QUIT
        CreateMenuButton(panelGo.transform, "QUIT", 18f, QuitGame);

        expandedMenuPanel = panelGo;
    }

    private void RefreshExpandedMenuButtons()
    {
        bool hasSave = SaveSystem.HasAnySave();
        if (primaryActionLabel != null)
            primaryActionLabel.text = hasSave ? "CONTINUE" : "NEW";
        if (secondaryNewGameBtn != null)
            secondaryNewGameBtn.SetActive(hasSave);
    }

    // =========================================================================
    // 2. PIXEL-ART OPEN JOURNAL BOOK (LOAD SAVE FILES)
    // =========================================================================

    private void OpenLoadJournal()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        selectedSlot = 1;
        RefreshJournalEntries();
        loadJournalPanel.SetActive(true);
        loadJournalPanel.transform.SetAsLastSibling();
    }

    private void BuildLoadJournalPanel()
    {
        var overlay = CreateOverlayBackdrop("LoadJournalOverlay");

        // Open pixel-art book container (proportional viewport sizing)
        var bookGo = new GameObject("JournalBookFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bookGo.transform.SetParent(overlay.transform, false);
        AnchorRect(bookGo.GetComponent<RectTransform>(), new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f));

        var bookImg = bookGo.GetComponent<Image>();
        if (journalBookSprite != null)
        {
            bookImg.sprite = journalBookSprite;
            bookImg.preserveAspect = true;
            bookImg.color = Color.white;
        }
        else
        {
            bookImg.sprite = whiteSprite;
            bookImg.color = new Color32(236, 218, 178, 255);
            var outline = bookGo.AddComponent<Outline>();
            outline.effectColor = new Color32(84, 52, 26, 255);
            outline.effectDistance = new Vector2(6f, -6f);
        }

        // --- LEFT PAGE: Journal Entries List ---
        var leftPage = new GameObject("LeftPage", typeof(RectTransform));
        leftPage.transform.SetParent(bookGo.transform, false);
        var lrt = leftPage.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0.09f, 0.13f);
        lrt.anchorMax = new Vector2(0.47f, 0.87f);
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        var leftHeader = CreateText(leftPage.transform, "ADVENTURE JOURNAL", 24f, ColInkDark, TextAlignmentOptions.Center);
        AnchorRect(leftHeader.rectTransform, new Vector2(0f, 0.88f), new Vector2(1f, 1f));

        // Ink divider under header
        var div = CreateBox(leftPage.transform, "InkDivider", ColInkMuted);
        AnchorRect(div.rectTransform, new Vector2(0.08f, 0.855f), new Vector2(0.92f, 0.865f));

        // 3 Journal Save Entry cards
        for (int i = 0; i < SaveSystem.MaxSlots; i++)
        {
            int slotNum = i + 1;
            float top = 0.81f - i * 0.255f;
            float bot = top - 0.22f;

            var cardGo = new GameObject($"JournalSlot_{slotNum}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(leftPage.transform, false);
            AnchorRect(cardGo.GetComponent<RectTransform>(), new Vector2(0.04f, bot), new Vector2(0.96f, top));

            var img = cardGo.GetComponent<Image>();
            img.sprite = whiteSprite;
            img.color = ColPageCardIdle;
            slotBgs[i] = img;

            var outl = cardGo.AddComponent<Outline>();
            outl.effectColor = new Color32(118, 86, 52, 180);
            outl.effectDistance = new Vector2(2f, -2f);

            var lbl = CreateText(cardGo.transform, $"Entry {slotNum}", 18f, ColInkDark, TextAlignmentOptions.MidlineLeft);
            AnchorRect(lbl.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            lbl.textWrappingMode = TextWrappingModes.Normal;
            slotLabels[i] = lbl;

            var btn = cardGo.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                selectedSlot = slotNum;
                RefreshJournalEntries();
            });
            slotButtons[i] = btn;
        }

        // --- RIGHT PAGE: Selected Entry Details + Actions ---
        var rightPage = new GameObject("RightPage", typeof(RectTransform));
        rightPage.transform.SetParent(bookGo.transform, false);
        var rrt = rightPage.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.53f, 0.13f);
        rrt.anchorMax = new Vector2(0.91f, 0.87f);
        rrt.offsetMin = Vector2.zero;
        rrt.offsetMax = Vector2.zero;

        detailTitleText = CreateText(rightPage.transform, "CHAPTER I", 23f, ColInkDark, TextAlignmentOptions.TopLeft);
        AnchorRect(detailTitleText.rectTransform, new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.97f));
        detailTitleText.textWrappingMode = TextWrappingModes.Normal;

        var divR = CreateBox(rightPage.transform, "InkDividerR", ColInkMuted);
        AnchorRect(divR.rectTransform, new Vector2(0.04f, 0.745f), new Vector2(0.96f, 0.755f));

        detailExcerptText = CreateText(rightPage.transform, "", 19f, ColInkDark, TextAlignmentOptions.TopLeft);
        AnchorRect(detailExcerptText.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.71f));
        detailExcerptText.textWrappingMode = TextWrappingModes.Normal;

        detailMetaText = CreateText(rightPage.transform, "", 16f, ColInkMuted, TextAlignmentOptions.TopLeft);
        AnchorRect(detailMetaText.rectTransform, new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.40f));
        detailMetaText.textWrappingMode = TextWrappingModes.Normal;

        // Bottom buttons on right page
        journalLoadBtn = CreateSmallButton(rightPage.transform, "LOAD ENTRY", new Color32(46, 92, 54, 245), () =>
        {
            if (SaveSystem.SlotExists(selectedSlot)) SaveSystem.LoadSaveAndPlay(selectedSlot);
            else SaveSystem.StartNewGame(selectedSlot);
        });
        AnchorRect(journalLoadBtn.GetComponent<RectTransform>(), new Vector2(0.04f, 0.10f), new Vector2(0.54f, 0.21f));
        journalLoadBtnText = journalLoadBtn.GetComponentInChildren<TMP_Text>();

        journalDeleteBtn = CreateSmallButton(rightPage.transform, "ERASE", new Color32(124, 42, 42, 235), () =>
        {
            SaveSystem.DeleteSlot(selectedSlot);
            RefreshJournalEntries();
            RefreshExpandedMenuButtons();
        });
        AnchorRect(journalDeleteBtn.GetComponent<RectTransform>(), new Vector2(0.58f, 0.10f), new Vector2(0.96f, 0.21f));

        var closeBookBtn = CreateSmallButton(rightPage.transform, "CLOSE BOOK", new Color32(58, 44, 32, 240), () =>
        {
            loadJournalPanel.SetActive(false);
        });
        AnchorRect(closeBookBtn.GetComponent<RectTransform>(), new Vector2(0.22f, -0.02f), new Vector2(0.78f, 0.08f));

        loadJournalPanel = overlay;
    }

    private void RefreshJournalEntries()
    {
        string[] romans = { "I", "II", "III" };
        for (int i = 0; i < SaveSystem.MaxSlots; i++)
        {
            int slotNum = i + 1;
            var data = SaveSystem.LoadSlotData(slotNum);
            bool isSel = (selectedSlot == slotNum);
            slotBgs[i].color = isSel ? ColPageCardSelected : ColPageCardIdle;

            if (data != null)
            {
                slotLabels[i].text = $"ENTRY {romans[i]}: {data.chapterTitle}\n<size=14>{data.savedAt}</size>";
                slotLabels[i].color = ColInkDark;
            }
            else
            {
                slotLabels[i].text = $"ENTRY {romans[i]}: — Empty Page —\n<size=14>Unwritten Tale</size>";
                slotLabels[i].color = ColInkMuted;
            }
        }

        var active = SaveSystem.LoadSlotData(selectedSlot);
        if (active != null)
        {
            detailTitleText.text = active.chapterTitle;
            detailExcerptText.text = $"\"{active.journalExcerpt}\"";
            string relic = active.hasDawnshard ? "  •  Kael's Dawnshard" : "";
            detailMetaText.text = $"Location: {active.sceneName}\nVitality: {active.playerHp}/{active.playerMaxHp}{relic}\nRecorded: {active.savedAt}";
            journalLoadBtnText.text = "LOAD ENTRY";
            journalDeleteBtn.interactable = true;
        }
        else
        {
            detailTitleText.text = $"Entry {romans[selectedSlot - 1]} — Blank Page";
            detailExcerptText.text = "No ink has touched this parchment yet.\n\nBegin a new journey in Vaelwood to record your tale here.";
            detailMetaText.text = "Status: Empty Slot";
            journalLoadBtnText.text = "BEGIN NEW";
            journalDeleteBtn.interactable = false;
        }
    }

    // =========================================================================
    // 3. PIXEL-ART SETTINGS PANEL (GRAPHICS, KEYBINDS, SOUND)
    // =========================================================================

    private void OpenSettings()
    {
        if (loadJournalPanel != null) loadJournalPanel.SetActive(false);
        listeningKeyAction = null;
        RefreshSettingsValues();
        SwitchSettingsTab(0);
        settingsPanel.SetActive(true);
        settingsPanel.transform.SetAsLastSibling();
    }

    private void BuildSettingsPanel()
    {
        var overlay = CreateOverlayBackdrop("SettingsOverlay");

        var frame = CreateBox(overlay.transform, "SettingsFrame", ColPanelDark);
        AnchorRect(frame.rectTransform, new Vector2(0.14f, 0.09f), new Vector2(0.86f, 0.91f));
        var outline = frame.gameObject.AddComponent<Outline>();
        outline.effectColor = ColGoldBorder;
        outline.effectDistance = new Vector2(3f, -3f);

        var header = CreateText(frame.transform, "SETTINGS", 30f, ColTextGold, TextAlignmentOptions.Center);
        AnchorRect(header.rectTransform, new Vector2(0.1f, 0.88f), new Vector2(0.9f, 0.97f));

        // 3 Tabs: GRAPHICS | KEYBINDS | SOUND
        var gBtn = CreateSmallButton(frame.transform, "GRAPHICS", ColBtnIdle, () => SwitchSettingsTab(0));
        AnchorRect(gBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.77f), new Vector2(0.34f, 0.855f));
        graphicsTabBg = gBtn.GetComponent<Image>();

        var kBtn = CreateSmallButton(frame.transform, "KEYBINDS", ColBtnIdle, () => SwitchSettingsTab(1));
        AnchorRect(kBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.77f), new Vector2(0.64f, 0.855f));
        keybindsTabBg = kBtn.GetComponent<Image>();

        var sBtn = CreateSmallButton(frame.transform, "SOUND", ColBtnIdle, () => SwitchSettingsTab(2));
        AnchorRect(sBtn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.77f), new Vector2(0.94f, 0.855f));
        soundTabBg = sBtn.GetComponent<Image>();

        // --- GRAPHICS TAB ---
        graphicsTabContent = CreateTabContainer(frame.transform, "GraphicsTab");
        fullscreenValText = CreateSettingToggleRow(graphicsTabContent.transform, "FULLSCREEN", 0.76f, () =>
        {
            GameSettingsManager.Fullscreen = !GameSettingsManager.Fullscreen;
            RefreshSettingsValues();
        });
        resolutionValText = CreateSettingToggleRow(graphicsTabContent.transform, "RESOLUTION", 0.55f, () =>
        {
            GameSettingsManager.ResolutionIndex = (GameSettingsManager.ResolutionIndex + 1) % GameSettingsManager.Resolutions.Length;
            RefreshSettingsValues();
        });
        qualityValText = CreateSettingToggleRow(graphicsTabContent.transform, "QUALITY", 0.34f, () =>
        {
            GameSettingsManager.QualityIndex = (GameSettingsManager.QualityIndex + 1) % 3;
            RefreshSettingsValues();
        });
        vsyncValText = CreateSettingToggleRow(graphicsTabContent.transform, "VSYNC", 0.13f, () =>
        {
            GameSettingsManager.VSync = !GameSettingsManager.VSync;
            RefreshSettingsValues();
        });

        // --- KEYBINDS TAB ---
        keybindsTabContent = CreateTabContainer(frame.transform, "KeybindsTab");
        keybindValueTexts.Clear();
        for (int i = 0; i < GameSettingsManager.DefaultKeybinds.Length; i++)
        {
            string action = GameSettingsManager.DefaultKeybinds[i].action;
            int col = i % 2;
            int row = i / 2;
            float xMin = col == 0 ? 0.02f : 0.52f;
            float xMax = col == 0 ? 0.48f : 0.98f;
            float yTop = 0.94f - row * 0.165f;
            float yBot = yTop - 0.135f;

            var rowGo = new GameObject($"Bind_{action}", typeof(RectTransform));
            rowGo.transform.SetParent(keybindsTabContent.transform, false);
            AnchorRect(rowGo.GetComponent<RectTransform>(), new Vector2(xMin, yBot), new Vector2(xMax, yTop));

            var lbl = CreateText(rowGo.transform, action.ToUpperInvariant(), 17f, ColTextLight, TextAlignmentOptions.MidlineLeft);
            AnchorRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.58f, 1f));

            var bindBtn = CreateSmallButton(rowGo.transform, GameSettingsManager.GetKeybind(action), ColBtnIdle, () =>
            {
                listeningKeyAction = action;
                if (keybindValueTexts.TryGetValue(action, out var t)) t.text = "...";
            });
            AnchorRect(bindBtn.GetComponent<RectTransform>(), new Vector2(0.60f, 0.08f), new Vector2(1f, 0.92f));
            keybindValueTexts[action] = bindBtn.GetComponentInChildren<TMP_Text>();
        }

        var resetKeysBtn = CreateSmallButton(keybindsTabContent.transform, "RESET DEFAULTS", new Color32(102, 52, 42, 235), () =>
        {
            listeningKeyAction = null;
            GameSettingsManager.ResetKeybinds();
            RefreshSettingsValues();
        });
        AnchorRect(resetKeysBtn.GetComponent<RectTransform>(), new Vector2(0.32f, 0.0f), new Vector2(0.68f, 0.105f));

        // --- SOUND TAB ---
        soundTabContent = CreateTabContainer(frame.transform, "SoundTab");
        masterVolValText = CreateVolumeRow(soundTabContent.transform, "MASTER VOLUME", 0.72f, GameSettingsManager.MasterVolume, v =>
        {
            GameSettingsManager.MasterVolume = v;
            RefreshSettingsValues();
        });
        musicVolValText = CreateVolumeRow(soundTabContent.transform, "MUSIC VOLUME", 0.48f, GameSettingsManager.MusicVolume, v =>
        {
            GameSettingsManager.MusicVolume = v;
            RefreshSettingsValues();
        });
        sfxVolValText = CreateVolumeRow(soundTabContent.transform, "SFX VOLUME", 0.24f, GameSettingsManager.SfxVolume, v =>
        {
            GameSettingsManager.SfxVolume = v;
            RefreshSettingsValues();
        });

        // BACK button
        var backBtn = CreateSmallButton(frame.transform, "BACK", new Color32(46, 78, 54, 240), () =>
        {
            listeningKeyAction = null;
            settingsPanel.SetActive(false);
        });
        AnchorRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.04f), new Vector2(0.64f, 0.125f));

        settingsPanel = overlay;
    }

    private void SwitchSettingsTab(int tabIdx)
    {
        listeningKeyAction = null;
        graphicsTabContent.SetActive(tabIdx == 0);
        keybindsTabContent.SetActive(tabIdx == 1);
        soundTabContent.SetActive(tabIdx == 2);

        graphicsTabBg.color = tabIdx == 0 ? ColBtnHover : ColBtnIdle;
        keybindsTabBg.color = tabIdx == 1 ? ColBtnHover : ColBtnIdle;
        soundTabBg.color = tabIdx == 2 ? ColBtnHover : ColBtnIdle;
    }

    private void RefreshSettingsValues()
    {
        if (fullscreenValText != null) fullscreenValText.text = GameSettingsManager.Fullscreen ? "ON" : "OFF";
        if (resolutionValText != null) resolutionValText.text = GameSettingsManager.Resolutions[GameSettingsManager.ResolutionIndex].label;
        if (qualityValText != null)
        {
            string[] qNames = { "LOW", "MEDIUM", "HIGH" };
            qualityValText.text = qNames[Mathf.Clamp(GameSettingsManager.QualityIndex, 0, 2)];
        }
        if (vsyncValText != null) vsyncValText.text = GameSettingsManager.VSync ? "ON" : "OFF";

        if (masterVolValText != null) masterVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.MasterVolume * 100f)}%";
        if (musicVolValText != null) musicVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.MusicVolume * 100f)}%";
        if (sfxVolValText != null) sfxVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.SfxVolume * 100f)}%";

        foreach (var kv in keybindValueTexts)
        {
            kv.Value.text = GameSettingsManager.GetKeybind(kv.Key);
        }
    }

    // =========================================================================
    // UI BUILDER HELPERS
    // =========================================================================

    private GameObject CreateOverlayBackdrop(string name)
    {
        var bg = CreateBox(rootCanvas.transform, name, ColBgDim);
        AnchorRect(bg.rectTransform, Vector2.zero, Vector2.one);
        return bg.gameObject;
    }

    private GameObject CreateTabContainer(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        AnchorRect(go.GetComponent<RectTransform>(), new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.73f));
        return go;
    }

    private TMP_Text CreateSettingToggleRow(Transform parent, string label, float yBot, System.Action onClick)
    {
        var row = new GameObject($"Row_{label}", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        AnchorRect(row.GetComponent<RectTransform>(), new Vector2(0.04f, yBot), new Vector2(0.96f, yBot + 0.16f));

        var lbl = CreateText(row.transform, label, 22f, ColTextLight, TextAlignmentOptions.MidlineLeft);
        AnchorRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f));

        var btn = CreateSmallButton(row.transform, "...", ColBtnIdle, onClick);
        AnchorRect(btn.GetComponent<RectTransform>(), new Vector2(0.58f, 0.08f), new Vector2(1f, 0.92f));
        return btn.GetComponentInChildren<TMP_Text>();
    }

    private TMP_Text CreateVolumeRow(Transform parent, string label, float yBot, float initialVal, System.Action<float> onChanged)
    {
        var row = new GameObject($"Vol_{label}", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        AnchorRect(row.GetComponent<RectTransform>(), new Vector2(0.04f, yBot), new Vector2(0.96f, yBot + 0.18f));

        var lbl = CreateText(row.transform, label, 21f, ColTextLight, TextAlignmentOptions.MidlineLeft);
        AnchorRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.40f, 1f));

        // Build clean pixel-art slider
        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(row.transform, false);
        AnchorRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0.42f, 0.25f), new Vector2(0.84f, 0.75f));

        var track = CreateBox(sliderGo.transform, "Background", new Color32(34, 48, 38, 255));
        AnchorRect(track.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        AnchorRect(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));

        var fill = CreateBox(fillArea.transform, "Fill", ColGoldBorder);
        AnchorRect(fill.rectTransform, Vector2.zero, Vector2.one);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        AnchorRect(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        var handle = CreateBox(handleArea.transform, "Handle", ColTextLight);
        handle.rectTransform.sizeDelta = new Vector2(18f, 30f);

        var slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialVal;
        slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

        var valTxt = CreateText(row.transform, $"{Mathf.RoundToInt(initialVal * 100f)}%", 20f, ColTextGold, TextAlignmentOptions.MidlineRight);
        AnchorRect(valTxt.rectTransform, new Vector2(0.85f, 0f), new Vector2(1f, 1f));
        return valTxt;
    }

    private Button CreateMenuButton(Transform parent, string label, float maxFontSize, System.Action onClick)
    {
        var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.minHeight = 24f;

        var img = go.GetComponent<Image>();
        if (templeStoneButtonSprite != null)
        {
            img.sprite = templeStoneButtonSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
        }
        else
        {
            img.sprite = whiteSprite;
            img.color = ColBtnIdle;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = ColGoldBorder;
            outl.effectDistance = new Vector2(2f, -2f);
        }

        var btn = go.GetComponent<Button>();
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.24f, 1.12f, 1f);
        cb.pressedColor = new Color(0.80f, 0.85f, 0.78f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(() => onClick?.Invoke());

        var txt = CreateText(go.transform, label, maxFontSize, ColTextLight, TextAlignmentOptions.Center);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 9f;
        txt.fontSizeMax = maxFontSize;
        var shadow = txt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        AnchorRect(txt.rectTransform, new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.86f));
        return btn;
    }

    private Button CreateSmallButton(Transform parent, string label, Color bgCol, System.Action onClick)
    {
        var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var img = go.GetComponent<Image>();
        if (templeStoneButtonSprite != null && bgCol == ColBtnIdle)
        {
            img.sprite = templeStoneButtonSprite;
            img.color = Color.white;
        }
        else
        {
            img.sprite = whiteSprite;
            img.color = bgCol;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = ColGoldBorder;
            outl.effectDistance = new Vector2(1.5f, -1.5f);
        }

        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());

        var txt = CreateText(go.transform, label, 14f, ColTextLight, TextAlignmentOptions.Center);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 8f;
        txt.fontSizeMax = 16f;
        AnchorRect(txt.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f));
        return btn;
    }

    private Image CreateBox(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.color = color;
        return img;
    }

    private TMP_Text CreateText(Transform parent, string content, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (pixelFont != null) tmp.font = pixelFont;
        tmp.text = content;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        return tmp;
    }

    private static void AnchorRect(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
