using UI;
using UnityEngine;
using UnloadingArea;

namespace Paths
{
    [RequireComponent(typeof(LandPurchaseZone), typeof(LandPurchaseData))]
    public class LandPurchaseView : MonoBehaviour
    {
        private UnloadRequirementView _unloadRequirementView;
        private BridgeActivationAreaColor _activationAreaColor;
        private LandPurchaseData _purchaseData;
        private LandPurchaseZone _zone;
        private ListNecessarySupplies _necessarySupplies;

        public int Price
        {
            get
            {
                if (_necessarySupplies != null)
                {
                    return _necessarySupplies.GetRequiredAmount(Loot.LootType.Coins);
                }

                UnloadRequirementView view = _unloadRequirementView != null
                    ? _unloadRequirementView
                    : GetComponentInChildren<UnloadRequirementView>(true);
                ListNecessarySupplies supplies = view != null ? view.GetComponent<ListNecessarySupplies>() : null;

                return supplies != null ? supplies.GetRequiredAmount(Loot.LootType.Coins) : int.MaxValue;
            }
        }

        private void Awake()
        {
            _purchaseData = GetComponent<LandPurchaseData>();
            _zone = GetComponent<LandPurchaseZone>();

            _unloadRequirementView = GetComponentInChildren<UnloadRequirementView>(true);

            if (ValidateDependencies() == false)
            {
                enabled = false;
                return;
            }

            if (_unloadRequirementView.TryGetComponent(out ListNecessarySupplies listNecessarySupplies) == false)
            {
                Debug.LogError(
                    $"[{name}] Отсутствует компонент ListNecessarySupplies на {nameof(UnloadRequirementView)}. " +
                    "Без него не будет отображаться цена.",
                    this);
                return;
            }

            if (_unloadRequirementView.TryGetComponent(out BridgeActivationAreaColor bridgeActivationAreaColor)
                == false)
            {
                Debug.LogError(
                    $"[{name}] Отсутствует компонент ListNecessarySupplies на {nameof(BridgeActivationAreaColor)}. " +
                    "Без него не будет отображаться цена.",
                    this);
                return;
            }

            _necessarySupplies = listNecessarySupplies;
            _activationAreaColor = bridgeActivationAreaColor;
        }

        private void OnEnable()
        {
            if (_purchaseData != null)
            {
                _purchaseData.StateChanged += Refresh;
            }

            if (_zone != null)
            {
                _zone.PresenceChanged += Refresh;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_purchaseData != null)
            {
                _purchaseData.StateChanged -= Refresh;
            }

            if (_zone != null)
            {
                _zone.PresenceChanged -= Refresh;
            }
        }

        private void Start()
        {
            Refresh();
        }

        private bool ValidateDependencies()
        {
            bool isValid = true;

            isValid &= RequireComponent(
                _purchaseData,
                typeof(LandPurchaseData),
                "без него нечего покупать",
                ref isValid);
            isValid &= RequireComponent(
                _zone,
                typeof(LandPurchaseZone),
                "без неё не отслеживается присутствие игрока",
                ref isValid);
            isValid &= RequireComponent(
                _unloadRequirementView,
                typeof(UnloadRequirementView),
                "без него нет цены",
                ref isValid);

            if (_purchaseData != null && _purchaseData.LoadingDuration <= 0f)
            {
                Debug.LogError($"[{name}] LoadingDuration должно быть > 0", _purchaseData);
                isValid = false;
            }

            return isValid;
        }

        private bool RequireComponent(Object component, System.Type type, string consequence, ref bool isValid)
        {
            if (component != null)
            {
                return true;
            }

            Debug.LogError($"[{name}] Отсутствует компонент {type.Name}: {consequence}.", this);
            isValid = false;
            return false;
        }

        private void Refresh()
        {
            if (_purchaseData == null || _zone == null || _necessarySupplies == null)
            {
                return;
            }

            int currentCoins = _purchaseData.CurrentMoney;

            if (_unloadRequirementView != null)
            {
                _unloadRequirementView.SetResourceAmount(Loot.LootType.Coins, currentCoins, Price);
            }

            if (_activationAreaColor == null)
            {
                return;
            }

            if (currentCoins < Price)
            {
                _activationAreaColor.SetNotEnoughMoney();
            }
            else if (_zone.IsPlayerInside)
            {
                _activationAreaColor.SetPlayerEntered();
            }
            else
            {
                _activationAreaColor.SetEnoughMoney();
            }
        }
    }
}