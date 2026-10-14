using Animations;
using Paths;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class LandPurchaseView : MonoBehaviour
    {
        private const float PriceFillDuration = 0.3f;

        [SerializeField] private LandPurchaseData _purchaseData;
        [SerializeField] private LandPurchaseZone _zone;
        
        [SerializeField] private Canvas _canvas;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private TMP_Text _missingMoneyText;
        [SerializeField] private Image _progressFill;
        [SerializeField] private Placeholder _pricePlaceholder;
        
        [SerializeField] private Color _availableColor = Color.white;
        [SerializeField] private Color _unavailableColor = Color.red;

        private int _lastMoneyAppliedToPrice;
        private bool _hasInitializedPriceProgress;

        private void OnEnable()
        {
            if (_pricePlaceholder == null && _canvas != null)
                _pricePlaceholder = _canvas.GetComponentInChildren<Placeholder>(true);

            if (_purchaseData == null || _zone == null || _canvas == null ||
                _priceText == null || _progressFill == null || _pricePlaceholder == null)
            {
                Debug.LogError(
                    "IslandPurchaseView: назначь ссылки в Inspector.",
                    this);

                enabled = false;
                return;
            }

            _purchaseData.StateChanged += OnStateChanged;
            _zone.PresenceChanged += OnStateChanged;
            _zone.ProgressChanged += OnProgressChanged;

            Refresh();
            OnProgressChanged(_zone.Progress);
        }

        private void OnDisable()
        {
            if (_purchaseData != null)
            {
                _purchaseData.StateChanged -= OnStateChanged;
            }

            if (_zone != null)
            {
                _zone.PresenceChanged -= OnStateChanged;
                _zone.ProgressChanged -= OnProgressChanged;
            }
        }

        private void Refresh()
        {
            int missingMoney = _purchaseData.MissingMoney;

            _canvas.gameObject.SetActive(!_purchaseData.IsPurchased);
            _priceText.SetText("{0}", _purchaseData.Price);
            _priceText.color = missingMoney == 0
                ? _availableColor
                : _unavailableColor;

            int requiredMoney = Mathf.Max(1, _purchaseData.Price);
            int moneyAppliedToPrice = requiredMoney - missingMoney;
            if (!_hasInitializedPriceProgress)
            {
                _pricePlaceholder.SetProgress(moneyAppliedToPrice, requiredMoney);
                _hasInitializedPriceProgress = true;
            }
            else
            {
                _pricePlaceholder.AddAmountSmooth(
                    moneyAppliedToPrice - _lastMoneyAppliedToPrice,
                    PriceFillDuration);
            }

            _lastMoneyAppliedToPrice = moneyAppliedToPrice;

            _progressFill.enabled =
                _zone.IsPlayerInside && !_purchaseData.IsPurchased;

            if (_missingMoneyText != null)
            {
                _missingMoneyText.SetText("-{0}", missingMoney);
                _missingMoneyText.enabled =
                    _zone.IsPlayerInside && missingMoney > 0;
            }
        }

        private void OnStateChanged()
        {
            Refresh();
        }

        private void OnProgressChanged(float progress)
        {
            _progressFill.fillAmount = progress;
        }
    }
}
