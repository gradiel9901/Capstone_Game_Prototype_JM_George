using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.panelRoot != null && Instance.panelRoot.activeSelf;

    [Serializable]
    public class InventoryEntry
    {
        public string displayName;
        public string rarityLabel = "Basic";
        public Color rarityColor = new Color(0.84f, 0.87f, 0.94f, 1f);
        public int salvageValue = 15;
        public WeaponInfo weaponInfo;
        public Sprite icon;
    }

    [Serializable]
    public class QuestItemEntry
    {
        public string displayName;
        public string rarityLabel = "Quest Item";
        public Color rarityColor = new Color(0.38f, 0.88f, 1.0f, 1f);
        [TextArea(2, 4)] public string originDescription;
        public Sprite icon;
    }

    [Header("Panel & References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image playerPreviewImage;
    [SerializeField] private TMP_Text equippedWeaponText;
    [SerializeField] private TMP_Text previewStatsText;
    [SerializeField] private Image selectedIconImage;
    [SerializeField] private TMP_Text selectedTitleText;
    [SerializeField] private TMP_Text selectedStatsText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button equipButton;
    [SerializeField] private Button dropButton;
    [SerializeField] private Button salvageButton;
    [SerializeField] private Button closeButton;

    [Header("Animated Preview Frames (Down Idle)")]
    [SerializeField] private Sprite[] playerIdleFrames;
    [SerializeField] private float previewFps = 7.5f;

    [Header("15-Slot (5x3) Inventory Data & Views")]
    [SerializeField] private List<InventoryEntry> slots = new List<InventoryEntry>(15);
    [SerializeField] private List<QuestItemEntry> questItems = new List<QuestItemEntry>();
    [SerializeField] private List<Button> slotButtons = new List<Button>(15);
    [SerializeField] private List<Image> slotIcons = new List<Image>(15);
    [SerializeField] private List<GameObject> slotSelectedOutlines = new List<GameObject>(15);
    [SerializeField] private List<GameObject> slotEquippedBadges = new List<GameObject>(15);
    [SerializeField] private List<Image> slotRarityBars = new List<Image>(15);

    private int selectedIndex = 0;
    private bool showingQuestTab = false;
    private Button weaponsTabButton;
    private Button questTabButton;
    private Image weaponsTabBg;
    private Image questTabBg;
    private float previewTimer = 0f;
    private int previewFrameIdx = 0;
    private float feedbackClearTime = -1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureEventSystem();
        EnsureTabButtons();
        WireButtons();
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void EnsureTabButtons()
    {
        if (panelRoot == null || weaponsTabButton != null) return;
        var existingTabs = panelRoot.transform.Find("InventoryTabs");
        if (existingTabs != null)
        {
            weaponsTabButton = existingTabs.Find("WeaponsTab")?.GetComponent<Button>();
            questTabButton = existingTabs.Find("QuestTab")?.GetComponent<Button>();
            weaponsTabBg = weaponsTabButton != null ? weaponsTabButton.GetComponent<Image>() : null;
            questTabBg = questTabButton != null ? questTabButton.GetComponent<Image>() : null;
            if (weaponsTabButton != null) weaponsTabButton.onClick.AddListener(() => SwitchTab(false));
            if (questTabButton != null) questTabButton.onClick.AddListener(() => SwitchTab(true));
            return;
        }

        // Position tabs cleanly above the 5x3 grid on the right side of the inventory panel
        var tabsGo = new GameObject("InventoryTabs", typeof(RectTransform));
        tabsGo.layer = panelRoot.layer;
        tabsGo.transform.SetParent(panelRoot.transform, false);
        var trt = tabsGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(100f, -14f);
        trt.sizeDelta = new Vector2(320f, 34f);

        TMP_FontAsset fontRef = selectedTitleText != null ? selectedTitleText.font : null;
        weaponsTabButton = CreateTabButton(tabsGo.transform, "WeaponsTab", "Weapons", new Vector2(-78f, 0f), fontRef, () => SwitchTab(false), out weaponsTabBg);
        questTabButton = CreateTabButton(tabsGo.transform, "QuestTab", "Quest Items", new Vector2(78f, 0f), fontRef, () => SwitchTab(true), out questTabBg);
        UpdateTabVisuals();
    }

    private Button CreateTabButton(Transform parent, string goName, string label, Vector2 pos, TMP_FontAsset fontRef, UnityEngine.Events.UnityAction onClick, out Image bgImg)
    {
        var go = new GameObject(goName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(146f, 30f);

        bgImg = go.GetComponent<Image>();
        bgImg.color = new Color32(46, 38, 62, 255);
        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.layer = parent.gameObject.layer;
        txtGo.transform.SetParent(go.transform, false);
        var lrt = txtGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.sizeDelta = Vector2.zero;
        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        if (fontRef != null) tmp.font = fontRef;
        tmp.text = label;
        tmp.fontSize = 14f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return btn;
    }

    public void SwitchTab(bool questTab)
    {
        showingQuestTab = questTab;
        selectedIndex = 0;
        UpdateTabVisuals();
        RefreshUI();
    }

    private void UpdateTabVisuals()
    {
        if (weaponsTabBg != null)
            weaponsTabBg.color = !showingQuestTab ? new Color32(120, 74, 22, 255) : new Color32(42, 36, 56, 230);
        if (questTabBg != null)
            questTabBg.color = showingQuestTab ? new Color32(42, 118, 152, 255) : new Color32(42, 36, 56, 230);
    }

    public void AddQuestItem(string itemName, Sprite icon, string originDescription)
    {
        if (string.IsNullOrEmpty(itemName)) return;
        for (int i = 0; i < questItems.Count; i++)
        {
            if (questItems[i] != null && questItems[i].displayName == itemName)
                return;
        }
        questItems.Add(new QuestItemEntry
        {
            displayName = itemName,
            rarityLabel = "Quest Item",
            rarityColor = new Color(0.38f, 0.88f, 1.0f, 1f),
            originDescription = originDescription,
            icon = icon
        });
        if (IsOpen) RefreshUI();
    }

    public void ClearAllItems()
    {
        for (int i = 0; i < slots.Count; i++)
            slots[i] = new InventoryEntry();
        questItems.Clear();
        selectedIndex = 0;
        if (IsOpen) RefreshUI();
    }

    public void ClearQuestItems()
    {
        questItems.Clear();
        if (IsOpen) RefreshUI();
    }

    public List<string> GetUnlockedWeaponNames()
    {
        var result = new List<string>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].weaponInfo != null && !result.Contains(slots[i].weaponInfo.name))
                result.Add(slots[i].weaponInfo.name);
        }
        return result;
    }

    public List<string> GetQuestItemNames()
    {
        var result = new List<string>();
        for (int i = 0; i < questItems.Count; i++)
        {
            if (questItems[i] != null && !string.IsNullOrEmpty(questItems[i].displayName) && !result.Contains(questItems[i].displayName))
                result.Add(questItems[i].displayName);
        }
        return result;
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var existing = FindAnyObjectByType<EventSystem>();
        if (existing != null)
        {
            if (existing.GetComponent<BaseInputModule>() == null)
            {
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            return;
        }
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();
        DontDestroyOnLoad(esGo);
    }

    private void WireButtons()
    {
        for (int i = 0; i < slotButtons.Count; i++)
        {
            int idx = i;
            if (slotButtons[i] != null)
            {
                slotButtons[i].onClick.RemoveAllListeners();
                slotButtons[i].onClick.AddListener(() => SelectSlot(idx));
            }
        }

        if (equipButton != null)
        {
            equipButton.onClick.RemoveAllListeners();
            equipButton.onClick.AddListener(EquipSelected);
        }
        if (dropButton != null)
        {
            dropButton.onClick.RemoveAllListeners();
            dropButton.onClick.AddListener(DropSelected);
        }
        if (salvageButton != null)
        {
            salvageButton.onClick.RemoveAllListeners();
            salvageButton.onClick.AddListener(SalvageSelected);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => SetOpen(false));
        }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.iKey.wasPressedThisFrame)
        {
            Toggle();
        }
        else if (IsOpen && kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            SetOpen(false);
        }

        if (!IsOpen) return;

        AnimatePlayerPreview();

        if (feedbackClearTime > 0f && Time.unscaledTime >= feedbackClearTime)
        {
            feedbackClearTime = -1f;
            if (feedbackText != null) feedbackText.text = string.Empty;
        }
    }

    public void Toggle()
    {
        SetOpen(!(panelRoot != null && panelRoot.activeSelf));
    }

    public void SetOpen(bool open)
    {
        if (panelRoot == null) return;
        panelRoot.SetActive(open);
        if (open)
        {
            EnsureEventSystem();
            panelRoot.transform.SetAsLastSibling();
            if (feedbackText != null) feedbackText.text = string.Empty;
            RefreshUI();
        }
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= 15) return;
        selectedIndex = index;
        RefreshUI();
    }

    public void EquipSelected()
    {
        var entry = GetEntry(selectedIndex);
        if (entry == null || entry.weaponInfo == null) return;

        if (ActiveInventory.Instance != null)
        {
            ActiveInventory.Instance.EquipWeaponInActiveSlot(entry.weaponInfo, entry.icon);
            ShowFeedback($"Equipped {entry.displayName} (Slot {ActiveInventory.Instance.ActiveSlotIndex + 1})", new Color(0.62f, 0.96f, 1f, 1f));
        }
        RefreshUI();
    }

    public void DropSelected()
    {
        var entry = GetEntry(selectedIndex);
        if (entry == null || entry.weaponInfo == null) return;

        string droppedName = entry.displayName;
        WeaponInfo droppedInfo = entry.weaponInfo;
        Sprite droppedIcon = entry.icon;

        if (ActiveInventory.Instance != null)
        {
            ActiveInventory.Instance.ClearWeaponFromHotbar(droppedInfo);
        }

        if (PlayerController.Instance != null)
        {
            Vector3 dropOffset = (Vector3)(PlayerController.Instance.FacingDirection.normalized * 0.95f);
            if (dropOffset.sqrMagnitude < 0.01f) dropOffset = Vector3.right * 0.95f;
            DroppedWeaponPickup.Spawn(droppedInfo, droppedIcon, PlayerController.Instance.transform.position + dropOffset);
        }

        ClearSlot(selectedIndex);
        ShowFeedback($"Dropped {droppedName}", new Color(1f, 0.80f, 0.45f, 1f));
        RefreshUI();
    }

    public void SalvageSelected()
    {
        var entry = GetEntry(selectedIndex);
        if (entry == null || entry.weaponInfo == null) return;

        string salvagedName = entry.displayName;
        int reward = Mathf.Max(1, entry.salvageValue);
        WeaponInfo salvagedInfo = entry.weaponInfo;

        if (ActiveInventory.Instance != null)
        {
            ActiveInventory.Instance.ClearWeaponFromHotbar(salvagedInfo);
        }

        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.AddGold(reward);
        }

        ClearSlot(selectedIndex);
        ShowFeedback($"Salvaged {salvagedName} (+{reward})", new Color(0.55f, 1f, 0.65f, 1f));
        RefreshUI();
    }

    public bool TryAddItem(WeaponInfo info, Sprite icon)
    {
        if (info == null) return false;
        while (slots.Count < 15) slots.Add(new InventoryEntry());
        for (int i = 0; i < 15; i++)
        {
            if (slots[i] == null || slots[i].weaponInfo == null)
            {
                slots[i] = BuildEntryFromWeapon(info, icon);
                if (IsOpen) RefreshUI();
                return true;
            }
        }
        return false;
    }

    private InventoryEntry BuildEntryFromWeapon(WeaponInfo info, Sprite icon)
    {
        string n = info.name;
        string rarity = n.StartsWith("Legendary") ? "Legendary" : (n.StartsWith("Epic") ? "Epic" : "Basic");
        Color col = rarity == "Legendary"
            ? new Color(1f, 0.82f, 0.30f, 1f)
            : (rarity == "Epic" ? new Color(0.78f, 0.42f, 1f, 1f) : new Color(0.78f, 0.85f, 0.92f, 1f));
        int val = rarity == "Legendary" ? 100 : (rarity == "Epic" ? 45 : 15);
        return new InventoryEntry
        {
            displayName = FormatWeaponName(n),
            rarityLabel = rarity,
            rarityColor = col,
            salvageValue = val,
            weaponInfo = info,
            icon = icon
        };
    }

    private static string FormatWeaponName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "Unknown";
        return raw.Replace("Legendary", "Legendary ").Replace("Epic", "Epic ").Trim();
    }

    private InventoryEntry GetEntry(int idx)
    {
        if (idx < 0 || idx >= slots.Count) return null;
        return slots[idx];
    }

    private void ClearSlot(int idx)
    {
        if (idx < 0 || idx >= slots.Count) return;
        slots[idx] = new InventoryEntry();
    }

    public void RefreshUI()
    {
        WeaponInfo equippedInfo = ActiveInventory.Instance != null ? ActiveInventory.Instance.GetActiveWeaponInfo() : null;

        for (int i = 0; i < 15; i++)
        {
            if (showingQuestTab)
            {
                var qEntry = i < questItems.Count ? questItems[i] : null;
                bool hasQuest = qEntry != null && !string.IsNullOrEmpty(qEntry.displayName);

                if (i < slotIcons.Count && slotIcons[i] != null)
                {
                    slotIcons[i].gameObject.SetActive(hasQuest);
                    if (hasQuest)
                    {
                        slotIcons[i].sprite = qEntry.icon;
                        slotIcons[i].preserveAspect = true;
                        slotIcons[i].color = Color.white;
                    }
                }
                if (i < slotSelectedOutlines.Count && slotSelectedOutlines[i] != null)
                    slotSelectedOutlines[i].SetActive(i == selectedIndex);
                if (i < slotEquippedBadges.Count && slotEquippedBadges[i] != null)
                    slotEquippedBadges[i].SetActive(false);
                if (i < slotRarityBars.Count && slotRarityBars[i] != null)
                {
                    slotRarityBars[i].gameObject.SetActive(hasQuest);
                    if (hasQuest) slotRarityBars[i].color = qEntry.rarityColor;
                }
            }
            else
            {
                var entry = GetEntry(i);
                bool hasItem = entry != null && entry.weaponInfo != null;

                if (i < slotIcons.Count && slotIcons[i] != null)
                {
                    slotIcons[i].gameObject.SetActive(hasItem);
                    if (hasItem)
                    {
                        slotIcons[i].sprite = entry.icon;
                        slotIcons[i].preserveAspect = true;
                        slotIcons[i].color = Color.white;
                    }
                }

                if (i < slotSelectedOutlines.Count && slotSelectedOutlines[i] != null)
                    slotSelectedOutlines[i].SetActive(i == selectedIndex);

                if (i < slotEquippedBadges.Count && slotEquippedBadges[i] != null)
                    slotEquippedBadges[i].SetActive(hasItem && equippedInfo != null && entry.weaponInfo == equippedInfo);

                if (i < slotRarityBars.Count && slotRarityBars[i] != null)
                {
                    slotRarityBars[i].gameObject.SetActive(hasItem);
                    if (hasItem) slotRarityBars[i].color = entry.rarityColor;
                }
            }
        }

        // Update Player Preview info
        if (equippedWeaponText != null)
        {
            equippedWeaponText.text = equippedInfo != null ? $"Equipped: {FormatWeaponName(equippedInfo.name)}" : "Equipped: None";
        }
        if (previewStatsText != null)
        {
            int gold = EconomyManager.Instance != null ? EconomyManager.Instance.currentGold : 0;
            previewStatsText.text = equippedInfo != null
                ? $"DMG {equippedInfo.weaponDamage}  |  RNG {equippedInfo.weaponRange:0.#}\nCrystals: {gold}"
                : $"DMG --  |  RNG --\nCrystals: {gold}";
        }

        // Update Selected Item details & Action Buttons
        if (showingQuestTab)
        {
            var qSel = (selectedIndex >= 0 && selectedIndex < questItems.Count) ? questItems[selectedIndex] : null;
            bool validQ = qSel != null && !string.IsNullOrEmpty(qSel.displayName);

            if (selectedIconImage != null)
            {
                selectedIconImage.gameObject.SetActive(validQ);
                if (validQ)
                {
                    selectedIconImage.sprite = qSel.icon;
                    selectedIconImage.preserveAspect = true;
                }
            }
            if (selectedTitleText != null)
            {
                selectedTitleText.text = validQ ? $"{qSel.displayName} [{qSel.rarityLabel}]" : "Empty Quest Slot";
                selectedTitleText.color = validQ ? qSel.rarityColor : new Color(0.65f, 0.62f, 0.70f, 1f);
            }
            if (selectedStatsText != null)
            {
                selectedStatsText.text = validQ
                    ? qSel.originDescription
                    : "Select a Quest Item to read its origin.";
            }
            if (equipButton != null) equipButton.interactable = false;
            if (dropButton != null) dropButton.interactable = false;
            if (salvageButton != null) salvageButton.interactable = false;
            return;
        }

        // Update Selected Item details & Action Buttons
        var sel = GetEntry(selectedIndex);
        bool validSel = sel != null && sel.weaponInfo != null;

        if (selectedIconImage != null)
        {
            selectedIconImage.gameObject.SetActive(validSel);
            if (validSel)
            {
                selectedIconImage.sprite = sel.icon;
                selectedIconImage.preserveAspect = true;
            }
        }

        if (selectedTitleText != null)
        {
            selectedTitleText.text = validSel ? $"{sel.displayName} [{sel.rarityLabel}]" : "Empty Slot";
            selectedTitleText.color = validSel ? sel.rarityColor : new Color(0.65f, 0.62f, 0.70f, 1f);
        }

        if (selectedStatsText != null)
        {
            selectedStatsText.text = validSel
                ? $"DMG: {sel.weaponInfo.weaponDamage}   RNG: {sel.weaponInfo.weaponRange:0.#}   CD: {sel.weaponInfo.weaponCooldown:0.##}s   Salvage: +{sel.salvageValue}"
                : "Select a weapon to Equip, Drop, or Salvage.";
        }

        if (equipButton != null) equipButton.interactable = validSel;
        if (dropButton != null) dropButton.interactable = validSel;
        if (salvageButton != null) salvageButton.interactable = validSel;
    }

    private void AnimatePlayerPreview()
    {
        if (playerPreviewImage == null || playerIdleFrames == null || playerIdleFrames.Length == 0) return;
        previewTimer += Time.unscaledDeltaTime;
        float frameDur = 1f / Mathf.Max(1f, previewFps);
        if (previewTimer >= frameDur)
        {
            previewTimer -= frameDur;
            previewFrameIdx = (previewFrameIdx + 1) % playerIdleFrames.Length;
            playerPreviewImage.sprite = playerIdleFrames[previewFrameIdx];
        }
    }

    private void ShowFeedback(string msg, Color col)
    {
        if (feedbackText == null) return;
        feedbackText.text = msg;
        feedbackText.color = col;
        feedbackClearTime = Time.unscaledTime + 2.2f;
    }
}
