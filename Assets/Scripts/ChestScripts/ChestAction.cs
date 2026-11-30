using UnityEngine;
using TMPro;
using SER494.Gameplay.PlayerState;
using SER494.Gameplay.PlayerState.Unity;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;
using SER494.Gameplay.ExplorationMenu.Unity;
using System.Collections.Generic;

public class ChestAction : Action {

    private PlayerInventoryState pSInventory;

	[Header("Chest Objects")]
	[SerializeField] private string displayName;
	[SerializeField] private Transform top;
	[SerializeField] private Transform open;
	[SerializeField] private Transform close;
	[SerializeField] private Transform[] spawnPoints;

	[Header("Chest Items")]
    [SerializeField] private GameObject[] items;
    [SerializeField] private int materialCount;

	[Header("Chest Attributes")]
	[SerializeField] private float speed = 5F;
    [SerializeField] private bool canClose;
	[SerializeField] private ItemData lockId;
	[SerializeField] private bool setLock;
	[SerializeField] private Inventory inventory;

    private bool unlocked;
	private bool hasKey;

	private GameObject[] itemSpawned;
	private bool spawned;
	private bool isOpen;
	
	[Header("Chest UI")]
	[SerializeField] private MaterialRewardDisplay rewardDisplay;
	[SerializeField] private GameObject uiPrefab;
    [SerializeField] private Vector3 uiOffset = new Vector3(0, 1.5f, 0);
    [SerializeField] private float uiScale = .01f;
	private UIShake uiShake;
    private GameObject spawnedUI;
    private TextMeshProUGUI uiTextComponent;

    private void Start()
    {
		if (PlayerStateService.TryGetActive(out PlayerStateService service)
                && service.State != null)
            {
                PersistentPlayerState state = service.State;
                pSInventory = state.Inventory;
            }

		unlocked = !setLock || isOpen;
        if (uiPrefab != null)
        {
            spawnedUI = Instantiate(uiPrefab, transform.position + uiOffset, Quaternion.identity, transform);
            spawnedUI.transform.localScale = Vector3.one * uiScale;
            uiTextComponent = spawnedUI.GetComponentInChildren<TextMeshProUGUI>();
            spawnedUI.SetActive(false);
			uiTextComponent.text = setUiPrompt();
			uiShake = spawnedUI.GetComponentInChildren<UIShake>();
			uiShake.enabled = false;
        }
		itemSpawned = new GameObject[spawnPoints.Length + 1];
    }


	void Update ()
	{
		Quaternion toRot = isOpen ? open.rotation : close.rotation;
		if(top.rotation != toRot){
			top.rotation = Quaternion.Lerp(top.rotation, toRot, Time.deltaTime * speed);
		}

		if (setLock && !unlocked)
			checkForKey();
	}

	private void checkForKey()
	{
		if (pSInventory.GetCount(lockId.id) > 0)
		{
			hasKey = true;
			uiTextComponent.text = setUiPrompt();
		} else
		{
			hasKey = false;
			uiTextComponent.text = setUiPrompt();
		}



		/*string item = inventory.getSelectedHotbar();
		bool stateChange = item != null && item == lockId.id;

		if (stateChange == hasKey) return;

		hasKey = stateChange;
		uiTextComponent.text = setUiPrompt();*/
	}
	
	void spawnItem()
	{
		if (spawnPoints.Length > 0 && items.Length > 0) {
			int numSpawn = Random.Range(1, spawnPoints.Length + 1);
			for (int i = 0; i < numSpawn; i++) {
				GameObject item = items[Random.Range(0, items.Length)];
				itemSpawned[i] = Instantiate(item, spawnPoints[i].position, Quaternion.identity, spawnPoints[i]);
				itemSpawned[i].transform.SetParent(null);
				itemSpawned[i].transform.Rotate(0f, 0f, 0f);
				spawned = true;
			}
		}
	}
	public override void action(PlayerInteractor interactor) {
		if (!canClose && isOpen) return;
        		
		if (unlocked)
		{
			isOpen = canClose ? !isOpen : true;
			if (!spawned && isOpen) spawnItem();
			else if (spawned && !isOpen) {
				foreach (var item in itemSpawned)
					Destroy(item);
				spawned = false;
			}

			IReadOnlyList<InventoryItemPresentation> items = InventoryPresentationCatalog.AllKnownItems;
			var materials = new List<InventoryItemPresentation>();
			foreach (InventoryItemPresentation item in items)
			{
				if (item.Category != InventoryItemCategory.Consumable)
				{
					materials.Add(item);
				}
			}

			if (materials.Count > 0)
			{
				var addedMaterials = new Dictionary<string, int>();
				for (int i = 0; i < materialCount; i++)
				{
					InventoryItemPresentation item = materials[Random.Range(0, materials.Count)];
					int itemCount = Random.Range(1, 4);

					pSInventory.SetCount(item.ItemId, pSInventory.GetCount(item.ItemId) + itemCount);

					addedMaterials.TryGetValue(item.DisplayName, out int currCount);
					addedMaterials[item.DisplayName] = currCount + itemCount;

					Debug.Log("Added " + itemCount + " " + item.DisplayName);
				}

				if (rewardDisplay != null)
				{
					rewardDisplay.Show(addedMaterials);
				}
			}


            if (!canClose && isOpen) gameObject.layer = 0;
			unlocked = !setLock || isOpen;
		} else
		{
			int count = pSInventory.GetCount(lockId.id);
			string item = inventory.getSelectedHotbar();
			if ((item != null && item == lockId.id) || count > 0)
			{
				pSInventory.SetCount(lockId.id, count - 1);
				unlocked = true;
			} else {
					uiShake.shake();
			}
		}
		uiTextComponent.text = setUiPrompt();
	}

	public string setUiPrompt()
	{
		if (isOpen) return canClose ? "[E] Close " + displayName : "";
		if (unlocked) return "[E] Open " + displayName;
		if (hasKey) return "[E] Unlock " + displayName;
		return lockId.displayName + " Required to Open";
	}

    public override void showUI(bool show)
    {
        if (spawnedUI != null) spawnedUI.SetActive(show);
    }
}
