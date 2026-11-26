using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActiveInventory : Singleton<ActiveInventory>
{
    private int activeSlotIndexNum = 0;

    private PlayerControls playerControls;

    protected override void Awake()
    {
        base.Awake();

        playerControls = new PlayerControls();
    }

    private void Start()
    {
        playerControls.Inventory.Keyboard.performed += ctx => ToggleActiveSlot((int)ctx.ReadValue<float>());
    }

    private void OnEnable()
    {
        if (playerControls == null) playerControls = new PlayerControls();
        playerControls.Enable();
    }

    private void OnDisable()
    {
        try
        {
            playerControls?.Disable();
        }
        catch (System.Exception) { }
    }

    public int ActiveSlotIndex => activeSlotIndexNum;

    public WeaponInfo GetActiveWeaponInfo()
    {
        if (activeSlotIndexNum < 0 || activeSlotIndexNum >= transform.childCount) return null;
        var slot = transform.GetChild(activeSlotIndexNum).GetComponentInChildren<InventorySlot>();
        return slot != null ? slot.GetWeaponInfo() : null;
    }

    public void EquipWeaponInActiveSlot(WeaponInfo info, Sprite iconSprite)
    {
        if (activeSlotIndexNum < 0 || activeSlotIndexNum >= transform.childCount) return;
        Transform slotObj = transform.GetChild(activeSlotIndexNum);
        InventorySlot slot = slotObj.GetComponentInChildren<InventorySlot>();
        if (slot != null) slot.SetWeaponInfo(info);

        Transform itemChild = slotObj.Find("Item");
        if (itemChild != null)
        {
            itemChild.gameObject.SetActive(info != null);
            var img = itemChild.GetComponent<UnityEngine.UI.Image>();
            if (img != null && info != null)
            {
                img.sprite = iconSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
        }
        ChangeActiveWeapon();
    }

    public void ClearWeaponFromHotbar(WeaponInfo info)
    {
        if (info == null) return;
        bool clearedActive = false;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform slotObj = transform.GetChild(i);
            InventorySlot slot = slotObj.GetComponentInChildren<InventorySlot>();
            if (slot != null && slot.GetWeaponInfo() == info)
            {
                slot.SetWeaponInfo(null);
                Transform itemChild = slotObj.Find("Item");
                if (itemChild != null) itemChild.gameObject.SetActive(false);
                if (i == activeSlotIndexNum) clearedActive = true;
            }
        }
        if (clearedActive) ChangeActiveWeapon();
    }

    public void EquipStartingWeapon()
    {
        int startIdx = 0;
        for (int i = 0; i < transform.childCount; i++)
        {
            InventorySlot slot = transform.GetChild(i).GetComponentInChildren<InventorySlot>();
            if (slot != null && slot.GetWeaponInfo() != null)
            {
                startIdx = i;
                break;
            }
        }
        ToggleActiveHighlight(startIdx);
    }

    private void ToggleActiveSlot(int numValue)
    {
        ToggleActiveHighlight(numValue - 1);
    }

    private void ToggleActiveHighlight(int indexNum)
    {
        activeSlotIndexNum = indexNum;

        foreach (Transform inventorySlot in this.transform)
        {
            inventorySlot.GetChild(0).gameObject.SetActive(false);
        }

        this.transform.GetChild(indexNum).GetChild(0).gameObject.SetActive(true);

        ChangeActiveWeapon();
    }

    private void ChangeActiveWeapon()
    {

        if (ActiveWeapon.Instance.CurrentActiveWeapon != null)
        {
            GameObject oldWeapon = ActiveWeapon.Instance.CurrentActiveWeapon.gameObject;
            ActiveWeapon.Instance.WeaponNull();
            oldWeapon.SetActive(false);
            Destroy(oldWeapon);
        }

        Transform childTransform = transform.GetChild(activeSlotIndexNum);
        InventorySlot inventorySlot = childTransform.GetComponentInChildren<InventorySlot>();
        WeaponInfo weaponInfo = inventorySlot.GetWeaponInfo();

        if (weaponInfo == null)
        {
            ActiveWeapon.Instance.WeaponNull();
            return;
        }

        GameObject weaponToSpawn = weaponInfo.weaponPrefab;


        GameObject newWeapon = Instantiate(weaponToSpawn, ActiveWeapon.Instance.transform);

        //ActiveWeapon.Instance.transform.rotation = Quaternion.Euler(0, 0, 0);
        //newWeapon.transform.parent = ActiveWeapon.Instance.transform;

        ActiveWeapon.Instance.NewWeapon(newWeapon.GetComponent<MonoBehaviour>());
    }
}
