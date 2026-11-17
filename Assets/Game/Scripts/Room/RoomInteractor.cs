using UnityEngine;

public class RoomInteractor : MonoBehaviour
{
    [Header("Настройки взаимодействия")]
    [SerializeField] private Camera _roomCamera;
    [SerializeField] private float _interactDistance = 15f;
    [SerializeField] private LayerMask _interactableLayer;

    private void Awake()
    {
        if (_roomCamera == null) _roomCamera = GetComponent<Camera>();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            TryInteract();
    }

    private void TryInteract()
    {
        if (_roomCamera == null) return;

        // Если сейчас какой-то предмет в центре экрана, клик только по нему
        if (FindableItem.CurrentInspectedItem != null)
        {
            FindableItem.CurrentInspectedItem.FlyAwayAndDestroy();
            return;
        }

        Ray ray = _roomCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, _interactDistance, _interactableLayer))
        {
            // 1. Это предмет для поиска?
            FindableItem item = hit.collider.GetComponent<FindableItem>();
            if (item != null && item.CurrentState == FindableItem.ItemState.Idle)
            {
                item.StartInspection();
                return;
            }

            // 2. Это шкаф/сундук?
            OpenableContainer container = hit.collider.GetComponent<OpenableContainer>();
            if (container != null)
            {
                container.Toggle();
                Debug.Log($"Клик");
                return;
            }

            Debug.Log($"Клик по объекту: {hit.collider.name} (нет подходящего компонента)");
        }
    }
}