using UnityEngine;

namespace Room
{
    public class RoomInteractor : MonoBehaviour
    {
        [Header("Настройки взаимодействия")]
        [SerializeField] private Camera _roomCamera;
        [SerializeField] private float _interactDistance = 15f;
        [SerializeField] private LayerMask _interactableLayer;

        private void Awake()
        {
            if (_roomCamera == null)
            {
                _roomCamera = GetComponent<Camera>();
            }
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                TryInteract();
            }
        }

        private void TryInteract()
        {
            if (_roomCamera == null)
            {
                return;
            }

            if (FindableItem.CurrentInspectedItem != null)
            {
                FindableItem.CurrentInspectedItem.FlyAwayAndDestroy();
                return;
            }

            Ray ray = _roomCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, _interactDistance, _interactableLayer))
            {
                FindableItem item = hit.collider.GetComponent<FindableItem>();
                if (item != null && item.CurrentState == FindableItem.ItemState.Idle)
                {
                    item.StartInspection();
                    return;
                }

                OpenableContainer container = hit.collider.GetComponent<OpenableContainer>();
                if (container != null)
                {
                    container.Toggle();
                    return;
                }
            }
        }
    }
}
