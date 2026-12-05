using UnityEngine;

public class BluePotAction : Action
{
    
    public override void action(PlayerInteractor interactor)
    {
        interactor.ps.stamina += 40;
    }

    public override void showUI(bool show) {}
}