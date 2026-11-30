using UnityEngine;

public class InventoryPickUp : PickUp

{
    [Header("Object")]
    [SerializeField] private int uses;
    [SerializeField] private ItemData item;

    protected override void pickUp(PlayerInteractor interactor) 
        => interactor.inventory.addItem(item, uses);

}