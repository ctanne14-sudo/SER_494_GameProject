using UnityEngine;
using System.Collections.Generic;
using SER494.Gameplay.ExplorationMenu.Unity;
using SER494.Gameplay.PlayerState.Unity;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;
using SER494.Gameplay.PlayerState;
using System;

public class Hotbar : MonoBehaviour
{
    [Header("Plyaer Scripts")]
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private ItemDatabase db;
    [SerializeField] private PlayerSpeed ps;

    [Header("Hotbar")]
    [SerializeField] private HotbarSlot[] hotbarSlots;  //List of slots in hotbar

    [Header("Hand")]
    [SerializeField] private GameObject spawnPoint; //Spawn point for held items
    private PlayerInventoryState inventory;
    private int hbSelected = -1;            //Index of the selected hotbar slot

    private readonly KeyCode[] numKeys = {KeyCode.Alpha1, KeyCode.Alpha2,   //Keys for hotbar selection
        KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5};

    private PlayerInventoryState Inventory
    {
        get
        {
            if (inventory == null
                && PlayerStateService.TryGetActive(out PlayerStateService service)
                && service.State != null)
            {
                inventory = service.State.Inventory;
            }
            return inventory;
        }
    }
    
    /**
        Initializes the hotbar and inventory
    **/
    void Awake()
    {
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            hotbarSlots[i].setNum(i + 1);
        }
        HotbarBridge.Register(this, hotbarSlots.Length, GetHotbarItem, EquipFromMenu, ClearFromMenu);
    }


    void Update()
    {
        if (!HotbarBridge.IsAvailable)
        {
            HotbarBridge.Register(this, hotbarSlots.Length, GetHotbarItem, EquipFromMenu, ClearFromMenu);
        }

        if (ExplorationMenuInputGate.IsOpen)
        {
            return;
        }

        clearEmptySlots();

        //Gets the selected key (1-5) and sets the hotbar -0 for deselect
        for (int i = 0; i < numKeys.Length; i++)
            if (Input.GetKeyDown(numKeys[i])) selectHB(i);
        if (Input.GetKeyDown(KeyCode.Alpha0)) selectHB(-1);

        //Uses the selected hotbar item
        if (Input.GetMouseButtonUp(0))
            useItem();
    }

    void OnDestroy()
    {
        HotbarBridge.Unregister(this);
    }

    /**
        Uses the item if it has an action and uses left
    **/
    void useItem()
    {
        PlayerInventoryState inv = Inventory;
        string itemID = getSelectedHotbar();
        if (inv == null || string.IsNullOrEmpty(itemID)) return;
        if (!db.TryGet(itemID, out ItemData data) || data.prefab == null) return;


        Action action = data.prefab.GetComponent<Action>();
        if (action == null) return;
            
        if (inventory.TryConsume(itemID, 1)) 
        {
            action.action(interactor);
            if (inventory.GetCount(itemID) <= 0)
                hotbarSlots[hbSelected].clear();
        }        
    }

    private void clearEmptySlots()
    {
        PlayerInventoryState inv = Inventory;
        if (inv == null) return;

        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            string id = hotbarSlots[i].getItemID();
            if (string.IsNullOrEmpty(id)) continue;

            int count = inv.GetCount(id);
            if (count <= 0)
                hotbarSlots[i].clear();
            else
                hotbarSlots[i].setCount(count);
        }
    }

    /**
        Selects the hotbar slot (1-5)
            - Pressing same number deselects the item (ie 1 -> 1)
    **/
    public void selectHB(int index)
    {
        hbSelected = hbSelected == index ? -1 : index;
        bool select = hasHBSelected();
        for (int i = 0; i < hotbarSlots.Length; i++)
            hotbarSlots[i].setSelected(select && i == hbSelected);
        ps.changeMultiplier(select ? .8f : 1f); 
    }

    /**
        Returns selected hotbar item
    **/
    public string getSelectedHotbar() 
        => hbSelected >= 0 && hbSelected < hotbarSlots.Length ? hotbarSlots[hbSelected].getItemID() : null;

    /**
        Returns true if the a hotbar is selected
    **/
    public bool hasHBSelected() => hbSelected >= 0 && hbSelected < hotbarSlots.Length;

    private string GetHotbarItem(int slot)
        => slot >= 0 && slot < hotbarSlots.Length ? hotbarSlots[slot].getItemID() : null;
    

    private bool EquipFromMenu(int slot, string itemId)
    {
        PlayerInventoryState inv = Inventory;
        if (slot < 0 || slot >= hotbarSlots.Length || string.IsNullOrEmpty(itemId)) return false;
        if (inv == null || inv.GetCount(itemId) <= 0) return false;
        if (!db.TryGet(itemId, out _)) return false;          // unknown IDs would break HotbarSlot
        if (hotbarSlots[slot].getItemID() == itemId) return true;

        // One slot per item: moving it clears the old slot.
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (i != slot && hotbarSlots[i].getItemID() == itemId)
            {
                hotbarSlots[i].clear();
            }
        }

        hotbarSlots[slot].setItemID(itemId, spawnPoint);
        return true;
    }

    private bool ClearFromMenu(int slot)
    {
        if (slot < 0 || slot >= hotbarSlots.Length) return false;
        hotbarSlots[slot].clear();   // also destroys the held item if that slot was selected
        return true;
    }
}
