using Animations;
using Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Buildings
{
    public sealed class BuildingUpgradeSelector : MonoBehaviour
    {
        [Tooltip("Слои, по которым ищем дом.")]
        [SerializeField] private LayerMask _raycastMask = ~0;

        [SerializeField, Min(1f)] private float _maxRayDistance = 200f;

        [Tooltip("Насколько палец/мышь может сдвинуться, чтобы это ещё считалось тапом.")]
        [SerializeField, Min(1f)] private float _tapThreshold = 24f;

        private UpgradableBuilding _building;
        private BuildingUpgradeBoard _board;
        private AppearEffect _appearEffect;
        private Camera _camera;
        private bool _pointerDown;
        private Vector2 _pointerStart;
        private int _pointerId = -1;

        private void Awake()
        {
            _building = GetComponent<UpgradableBuilding>();
            _appearEffect = GetComponent<AppearEffect>();

            _camera = Camera.main;
        }

        private void Update()
        {
            if (_board == null ||
                _camera == null)
            {
                return;
            }

            HandleMouse();
            HandleTouch();
        }

        private void OnEnable()
        {
            _appearEffect.Builted += SetComponents;
        }

        private void OnDisable()
        {
            _appearEffect.Builted -= SetComponents;
        }

        public void SetComponents(BackpackStacks _, BuildingUpgradeBoard buildingUpgradeBoard)
        {
            _board = buildingUpgradeBoard;
        }

        private void HandleMouse()
        {
            if (Input.GetMouseButtonDown(0))
            {
                _pointerDown = true;
                _pointerStart = Input.mousePosition;
            }

            if (!Input.GetMouseButtonUp(0) ||
                !_pointerDown)
            {
                return;
            }

            _pointerDown = false;

            Vector2 position = Input.mousePosition;

            if (IsTap(position) &&
                !IsPointerOverUi(-1))
            {
                TrySelect(position);
            }
        }

        private void HandleTouch()
        {
            if (Input.touchCount == 0)
            {
                return;
            }

            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    BeginTouch(touch);
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Canceled:
                    CancelTouch(touch);
                    break;

                case TouchPhase.Ended:
                    EndTouch(touch);
                    break;
            }
        }

        private void BeginTouch(Touch touch)
        {
            _pointerDown = true;
            _pointerStart = touch.position;
            _pointerId = touch.fingerId;
        }

        private void CancelTouch(Touch touch)
        {
            if (touch.fingerId == _pointerId)
            {
                _pointerDown = false;
            }
        }

        private void EndTouch(Touch touch)
        {
            if (touch.fingerId != _pointerId)
            {
                return;
            }

            bool isTap = _pointerDown && IsTap(touch.position);
            bool overUi = IsPointerOverUi(touch.fingerId);
            _pointerDown = false;
            _pointerId = -1;

            if (isTap && !overUi)
            {
                TrySelect(touch.position);
            }
        }

        private bool IsTap(Vector2 position)
        {
            return Vector2.Distance(position, _pointerStart) <= _tapThreshold;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            return EventSystem.current != null &&
                   EventSystem.current.IsPointerOverGameObject(pointerId);
        }

        private void TrySelect(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);

            RaycastHit[] hits = Physics.RaycastAll(ray, _maxRayDistance, ~0, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                AppearEffect hitEffect = hit.collider.GetComponentInParent<AppearEffect>();

                if (hitEffect == null)
                {
                    continue;
                }

                if (_building == null || !_building.Owns(hit.transform))
                {
                    continue;
                }

                _board.Show(_building);
                return;
            }
        }
    }
}