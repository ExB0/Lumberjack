using UnityEngine;
using Paths;

namespace UI
{
    [RequireComponent(typeof(LandPurchaseZone), typeof(LandPurchaseZone))]
    public class LandPurchaseView : MonoBehaviour
    {
        [SerializeField] private UnloadRequirementView _unloadRequirementView;
        [SerializeField] private BridgeActivationAreaColor _activationAreaColor;

        private LandPurchaseData _purchaseData;
        private LandPurchaseZone _zone;

        private void Awake()
        {
            _purchaseData = GetComponent<LandPurchaseData>();
            _zone = GetComponent<LandPurchaseZone>();

            if (_purchaseData == null || _zone == null)
            {
                Debug.LogWarning("LandPurchaseView: LandPurchaseData или LandPurchaseZone не найден.", this);
                enabled = false;
                return;
            }

            if (_unloadRequirementView == null)
                Debug.LogWarning("LandPurchaseView: UnloadRequirementView цены не найден.", this);
            if (_activationAreaColor == null)
                Debug.LogWarning("LandPurchaseView: BridgeActivationAreaColor не найден.", this);
        }

        private void OnEnable()
        {
            _purchaseData.StateChanged += Refresh;
            _zone.PresenceChanged += Refresh;

            Refresh();
        }

        private void OnDisable()
        {
            _purchaseData.StateChanged -= Refresh;
            _zone.PresenceChanged -= Refresh;
        }

        private void Start()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (_purchaseData == null || _zone == null)
                return;

            if (_unloadRequirementView != null)
                _unloadRequirementView.SetResourceAmount(
                    Loot.LootType.Coins,
                    _purchaseData.CurrentMoney,
                    _purchaseData.Price);

            if (_activationAreaColor == null)
                return;

            if (!_zone.HasEnoughMoney)
                _activationAreaColor.SetNotEnoughMoney();
            else if (_zone.IsPlayerInside)
                _activationAreaColor.SetPlayerEntered();
            else
                _activationAreaColor.SetEnoughMoney();
        }
    }
}