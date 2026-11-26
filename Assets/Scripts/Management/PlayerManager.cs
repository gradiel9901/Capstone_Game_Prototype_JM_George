using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }

    [Serializable]
    public class WeaponLoadoutEntry
    {
        public WeaponInfo weaponInfo;
        public Sprite icon;
        public bool equipToHotbar = false;
    }

    [Serializable]
    public class QuestItemLoadoutEntry
    {
        public string itemName = Place2GameFlow.CrystalName;
        public Sprite icon;
        [TextArea(2, 4)] public string originDescription = Place2GameFlow.CrystalOrigin;
    }

    [Header("Test Mode Settings")]
    [Tooltip("If enabled, applies the Test Loadout automatically on Play Mode Start.")]
    [SerializeField] private bool applyTestLoadoutOnStart = false;
    [Tooltip("Prevents test loadouts from running in Standalone builds.")]
    [SerializeField] private bool disableInStandaloneBuild = true;

    [Header("Custom Test Loadout")]
    [SerializeField] private List<WeaponLoadoutEntry> testWeapons = new List<WeaponLoadoutEntry>();
    [SerializeField] private List<QuestItemLoadoutEntry> testQuestItems = new List<QuestItemLoadoutEntry>();

    public bool DisableInStandaloneBuild => disableInStandaloneBuild;
    public List<WeaponLoadoutEntry> TestWeapons => testWeapons;
    public List<QuestItemLoadoutEntry> TestQuestItems => testQuestItems;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
#if !UNITY_EDITOR
        if (disableInStandaloneBuild) return;
#endif
        if (applyTestLoadoutOnStart)
        {
            ApplyTestLoadout();
        }
    }

    public void ApplyTestLoadout()
    {
        if (InventoryUI.Instance == null)
        {
            Debug.LogWarning("[PlayerManager] InventoryUI.Instance not found in scene.");
            return;
        }

        int hotbarSlot = 0;
        foreach (var entry in testWeapons)
        {
            if (entry == null || entry.weaponInfo == null) continue;
            InventoryUI.Instance.TryAddItem(entry.weaponInfo, entry.icon);

            if (entry.equipToHotbar && ActiveInventory.Instance != null && hotbarSlot < ActiveInventory.Instance.transform.childCount)
            {
                EquipToHotbarSlot(hotbarSlot, entry.weaponInfo, entry.icon);
                hotbarSlot++;
            }
        }

        foreach (var q in testQuestItems)
        {
            if (q == null || string.IsNullOrEmpty(q.itemName)) continue;
            InventoryUI.Instance.AddQuestItem(q.itemName, q.icon, q.originDescription);
        }

        if (ActiveInventory.Instance != null && hotbarSlot > 0)
        {
            ActiveInventory.Instance.EquipStartingWeapon();
        }

        if (InventoryUI.IsOpen) InventoryUI.Instance.RefreshUI();
    }

    public void GiveAllTestWeapons()
    {
        if (InventoryUI.Instance == null) return;
        int hotbarSlot = 0;
        foreach (var entry in testWeapons)
        {
            if (entry == null || entry.weaponInfo == null) continue;
            InventoryUI.Instance.TryAddItem(entry.weaponInfo, entry.icon);
            if (ActiveInventory.Instance != null && hotbarSlot < 5 && entry.equipToHotbar)
            {
                EquipToHotbarSlot(hotbarSlot, entry.weaponInfo, entry.icon);
                hotbarSlot++;
            }
        }
        if (ActiveInventory.Instance != null && hotbarSlot > 0)
            ActiveInventory.Instance.EquipStartingWeapon();
        if (InventoryUI.IsOpen) InventoryUI.Instance.RefreshUI();
    }

    public void GiveAllTestQuestItems()
    {
        if (InventoryUI.Instance == null) return;
        foreach (var q in testQuestItems)
        {
            if (q == null || string.IsNullOrEmpty(q.itemName)) continue;
            InventoryUI.Instance.AddQuestItem(q.itemName, q.icon, q.originDescription);
        }
        if (InventoryUI.IsOpen) InventoryUI.Instance.RefreshUI();
    }

    public void ResetInventoryRuntime()
    {
        if (InventoryUI.Instance != null)
        {
            InventoryUI.Instance.ClearAllItems();
        }

        if (ActiveInventory.Instance != null)
        {
            for (int i = 0; i < ActiveInventory.Instance.transform.childCount; i++)
            {
                Transform slotObj = ActiveInventory.Instance.transform.GetChild(i);
                var slot = slotObj.GetComponentInChildren<InventorySlot>();
                if (slot != null) slot.SetWeaponInfo(null);
                Transform itemChild = slotObj.Find("Item");
                if (itemChild != null) itemChild.gameObject.SetActive(false);
            }
        }

        if (ActiveWeapon.Instance != null)
        {
            if (ActiveWeapon.Instance.CurrentActiveWeapon != null)
            {
                Destroy(ActiveWeapon.Instance.CurrentActiveWeapon.gameObject);
            }
            ActiveWeapon.Instance.WeaponNull();
        }
    }

    private void EquipToHotbarSlot(int index, WeaponInfo info, Sprite icon)
    {
        if (ActiveInventory.Instance == null) return;
        Transform slotObj = ActiveInventory.Instance.transform.GetChild(index);
        var slot = slotObj.GetComponentInChildren<InventorySlot>();
        if (slot != null) slot.SetWeaponInfo(info);

        Transform itemChild = slotObj.Find("Item");
        if (itemChild != null)
        {
            itemChild.gameObject.SetActive(info != null);
            var img = itemChild.GetComponent<UnityEngine.UI.Image>();
            if (img != null && info != null)
            {
                img.sprite = icon;
                img.preserveAspect = true;
                img.color = Color.white;
            }
        }
    }
}
