using UnityEngine;
using UnloadingArea;

namespace Player
{
    public class TraderInteractor : MonoBehaviour
    {
        [Header("Raycast")]
        [SerializeField] private Transform _rayOrigin;
        [SerializeField] private float _rayDistance = 1f;
        [SerializeField] private LayerMask _traderLayer;

        [Tooltip("Если true — взаимодействие идёт автоматически при наведении. " +
                 "Если false — нужно удерживать кнопку (см. _interactKey).")]
        [SerializeField] private bool _autoInteract = true;

        [Tooltip("Клавиша удержания, если _autoInteract = false.")]
        [SerializeField] private KeyCode _interactKey = KeyCode.E;

        [Header("References")]
        [SerializeField] private UnloadingAreaImpacter _impacter;

        [Header("Gizmos")]
        [Tooltip("Смещение точки старта луча вверх относительно transform.")]
        [SerializeField] private float _rayHeight = 1f;

        [Tooltip("Рисовать гизмо только когда объект выделен, или всегда.")]
        [SerializeField] private bool _alwaysDrawGizmos = false;

        private Trader _currentTrader;

        private void Awake()
        {
            _impacter = GetComponent<UnloadingAreaImpacter>();
            _rayOrigin = transform;

            if (_impacter == null)
                Debug.LogError($"[{nameof(TraderInteractor)}] UnloadingAreaImpacter not found.", this);
        }

        private void Update()
        {
            bool wantsInteract = _autoInteract || Input.GetKey(_interactKey);

            if (!wantsInteract)
            {
                ReleaseCurrent();
                return;
            }

            Vector3 origin = GetRayOrigin();
            Vector3 direction = GetRayDirection();

            if (Physics.Raycast(origin, direction, out RaycastHit hit,
                                _rayDistance, _traderLayer, QueryTriggerInteraction.Ignore))
            {
                Trader trader = hit.collider.GetComponentInParent<Trader>();

                if (trader != null)
                {
                    // Дистанция уже проверена рейкастом — _rayDistance.
                    // Дополнительная проверка через trader.InteractDistance больше не нужна.
                    if (_currentTrader != trader)
                    {
                        ReleaseCurrent();
                        _currentTrader = trader;
                    }

                    _currentTrader.StartInteraction(_impacter);
                    return;
                }
            }

            ReleaseCurrent();
        }

        private void ReleaseCurrent()
        {
            if (_currentTrader != null)
            {
                _currentTrader.StopInteraction();
                _currentTrader = null;
            }
        }

        private Vector3 GetRayOrigin()
        {
            Transform t = _rayOrigin != null ? _rayOrigin : transform;
            return t.position + Vector3.up * _rayHeight;
        }

        private Vector3 GetRayDirection()
        {
            Transform t = _rayOrigin != null ? _rayOrigin : transform;
            return t.forward;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_alwaysDrawGizmos) return;
            DrawTraderGizmos();
        }

        private void OnDrawGizmos()
        {
            if (!_alwaysDrawGizmos) return;
            DrawTraderGizmos();
        }

        private void DrawTraderGizmos()
        {
            Vector3 origin = GetRayOrigin();
            Vector3 direction = GetRayDirection();

            Gizmos.color = Color.white;
            Gizmos.DrawRay(origin, direction * _rayDistance);

            // Точка старта
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, 0.03f);

            // Кончик луча — там, где заканчивается зона взаимодействия
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin + direction * _rayDistance, 0.05f);
        }
#endif
    }
}