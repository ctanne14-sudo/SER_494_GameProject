using SER494.Gameplay.PlayerState.Unity;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;
using UnityEngine;

public class InventoryPickUp : PickUp

{
    [Header("Object")]
    [SerializeField] private int uses;
    [SerializeField] private ItemData item;

    protected override void pickUp(PlayerInteractor interactor)
    {
        if (PlayerStateService.TryGetActive(out PlayerStateService service)
                && service.State != null)
            {
                PersistentPlayerState state = service.State;
                state.Inventory.Add(item.id, uses);
            }
    }

}