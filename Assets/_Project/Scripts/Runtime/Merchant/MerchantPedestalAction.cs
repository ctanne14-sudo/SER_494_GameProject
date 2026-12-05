using Roguelike;
using SER494.Gameplay.ExplorationMenu.Unity;
using SER494.Gameplay.PlayerState;
using SER494.Gameplay.PlayerState.Unity;
using UnityEngine;
using PersistentPlayerState = SER494.Gameplay.PlayerState.PlayerState;

[RequireComponent(typeof(MerchantPedestal))]
public class MerchantPedestalAction : Action
{
    private const float FeedbackDuration = 2f;

    private MerchantPedestal pedestal;
    private bool showPrompt;
    private string feedback = "";
    private float feedbackUntil;

    private void Awake()
    {
        pedestal = GetComponent<MerchantPedestal>();
    }

    public override void action(PlayerInteractor interactor)
    {
        if (pedestal == null || !pedestal.HasOffer)
        {
            return;
        }

        string offerName = pedestal.Offer.DisplayName;
        int price = pedestal.Price;

        if (pedestal.TryBuy(new PlayerStateCustomer()))
        {
            ShowFeedback("Bought " + offerName + " for " + price + " gold");
        }
        else
        {
            ShowFeedback("Not enough gold for " + offerName);
        }
    }

    public override void showUI(bool show)
    {
        showPrompt = show;
    }

    private void ShowFeedback(string text)
    {
        feedback = text;
        feedbackUntil = Time.unscaledTime + FeedbackDuration;
    }

    private void OnGUI()
    {
        if (ExplorationMenuInputGate.IsOpen)
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.box) { fontSize = 26, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        const float width = 700f;
        const float height = 60f;
        Rect rect = new Rect((Screen.width - width) / 2f, Screen.height - 190f, width, height);

        if (Time.unscaledTime < feedbackUntil)
        {
            GUI.Box(rect, feedback, style);
        }
        else if (showPrompt && pedestal != null && pedestal.HasOffer)
        {
            GUI.Box(rect, "[E] Buy " + pedestal.Offer.DisplayName + " for " + pedestal.Price + " gold   (you have " + PlayerStateCustomer.CurrentGold() + ")", style);
        }
    }

    private sealed class PlayerStateCustomer : IMerchantCustomer
    {
        public int Gold => CurrentGold();

        public static int CurrentGold()
        {
            return TryGetState(out PersistentPlayerState state) ? state.Currencies.Gold : 0;
        }

        public bool TrySpend(int amount)
        {
            if (!TryGetState(out PersistentPlayerState state))
            {
                return false;
            }
            if (amount <= 0)
            {
                return true;
            }
            return state.Currencies.TrySpend(PlayerCurrencyState.GoldCurrencyId, amount);
        }

        public void Receive(MerchantOffer offer, GameObject display)
        {
            if (TryGetState(out PersistentPlayerState state))
            {
                state.Inventory.Add(offer.Key, 1);
            }
        }

        private static bool TryGetState(out PersistentPlayerState state)
        {
            state = null;
            if (PlayerStateService.TryGetActive(out PlayerStateService service) && service.State != null)
            {
                state = service.State;
            }
            return state != null;
        }
    }
}