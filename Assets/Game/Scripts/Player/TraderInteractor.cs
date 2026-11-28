using UnityEngine;
using UnloadingArea.Trading;

namespace Player
{
    [RequireComponent(typeof(UnloadingAreaImpacter), typeof(TraderDetector))]
    public class TraderInteractor : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private bool _autoInteract = true;

        [SerializeField] private KeyCode _interactKey = KeyCode.E;

        [Header("References")]
        [SerializeField] private UnloadingAreaImpacter _impacter;

        private TraderDetector _traderDetector;
        private Trader _currentTrader;

        private void Awake()
        {
            _impacter = GetComponent<UnloadingAreaImpacter>();
            _traderDetector = GetComponent<TraderDetector>();
        }

        private void Update()
        {
            if (!_autoInteract && !Input.GetKey(_interactKey))
            {
                ReleaseCurrent();
                return;
            }

            Trader targetTrader = _traderDetector.CurrentTrader;
            if (_currentTrader != targetTrader)
            {
                ReleaseCurrent();
                _currentTrader = targetTrader;
            }

            _currentTrader?.StartInteraction(_impacter);
        }

        private void OnDisable()
        {
            ReleaseCurrent();
        }

        private void ReleaseCurrent()
        {
            if (_currentTrader != null)
            {
                _currentTrader.StopInteraction();
            }

            _currentTrader = null;
        }
    }
}
