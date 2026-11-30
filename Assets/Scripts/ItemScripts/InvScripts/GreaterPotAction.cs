using UnityEngine;

public class GreaterPotAction : Action
{
    public override void action(PlayerInteractor interactor)
    {
        interactor.hc.healPlayer(100);
    }

    public override void showUI(bool show) {}
}