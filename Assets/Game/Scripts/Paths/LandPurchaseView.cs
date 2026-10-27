using UnityEngine;
using UI;

namespace Paths
{
    [RequireComponent(typeof(LandPurchaseZone), typeof(LandPurchaseZone))]
    public class LandPurchaseView : MonoBehaviour
    {
        private UnloadRequirementView _unloadRequirementView;
        private BridgeActivationAreaColor _activationAreaColor;
        private LandPurchaseData _purchaseData;
        private LandPurchaseZone _zone;

        private void Awake()
        {
            _purchaseData = GetComponent<LandPurchaseData>();
            _zone = GetComponent<LandPurchaseZone>();

            _unloadRequirementView = GetComponentInChildren<UnloadRequirementView>(true);
            _activationAreaColor = GetComponentInChildren<BridgeActivationAreaColor>(true);

            if (ValidateDependencies() == false)
            {
                enabled = false;
                return;
            }
        }

        private bool ValidateDependencies()
        {
            bool isValid = true;

            isValid &= RequireComponent(
                _purchaseData,
                typeof(LandPurchaseData),
                "без него нечего покупать и не от чего брать цену/длительность загрузки",
                ref isValid);

            isValid &= RequireComponent(
                _zone,
                typeof(LandPurchaseZone),
                "без неё не отслеживается присутствие игрока и прогресс",
                ref isValid);

            if (_purchaseData != null && _purchaseData.LoadingDuration <= 0f)
            {
                Debug.LogError(
                    $"[{name}] LandPurchaseData: LoadingDuration = {_purchaseData.LoadingDuration}. " +
                    "Должно быть > 0, иначе прогресс покупки не считается.",
                    _purchaseData);
                isValid = false;
            }

            WarnIfMissing(_unloadRequirementView,typeof(UnloadRequirementView),"цена не будет отображаться в UI");

            WarnIfMissing(_activationAreaColor,typeof(BridgeActivationAreaColor),"подсветка зоны активации не будет работать");

            return isValid;
        }

        private bool RequireComponent(Object component,System.Type type,string consequence,ref bool isValid)
        {
            if (component != null)
                return true;

            Debug.LogError(
                $"[{name}] Отсутствует обязательный компонент {type.Name}: {consequence}. " +
                $"Добавь {type.Name} на объект \"{name}\" или назначь ссылку в инспекторе LandPurchaseView.",
                this);

            isValid = false;
            return false;
        }

        private void WarnIfMissing(Object component,System.Type type,string consequence)
        {
            if (component != null)
                return;

            Debug.LogWarning(
                $"[{name}] Не найден {type.Name}: {consequence}. " +
                $"Добавь {type.Name} в дочерние объекты \"{name}\" или назначь ссылку в инспекторе.",
                this);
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