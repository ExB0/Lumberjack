using UnityEngine;
using DG.Tweening;

public class FindableItem : MonoBehaviour
{
    public enum ItemState
    {
        Idle,
        FlyingToCenter,
        Inspecting,
        FlyingAway
    }

    public ItemState CurrentState { get; private set; } = ItemState.Idle;
    public static FindableItem CurrentInspectedItem { get; private set; }

    private RoomSearchManager _manager;
    private Camera _roomCamera;
    private Vector3 _worldScale; // Используем МИРОВОЙ масштаб
    private Collider _collider;
    private Rigidbody _rb;

    private void Awake()
    {
        _worldScale = transform.lossyScale; // Реальный масштаб в мире (учитывая родителей)
        _collider = GetComponent<Collider>();
        _rb = GetComponent<Rigidbody>();
    }

    public void Setup(RoomSearchManager manager, Camera roomCamera)
    {
        _manager = manager;
        _roomCamera = roomCamera;
    }

    public void StartInspection()
    {
        if (CurrentState != ItemState.Idle) return;

        CurrentState = ItemState.FlyingToCenter;
        CurrentInspectedItem = this;

        // 🔑 ГЛАВНЫЙ ФИКС: Открепляем от родителя, сохраняя мировую позицию/поворот/масштаб
        transform.SetParent(null, true);

        // Отключаем физику, чтобы она не мешала анимации (если Rigidbody есть)
        if (_rb != null) _rb.isKinematic = true;
        if (_collider != null) _collider.enabled = false;

        // Вычисляем точку в центре экрана (2 метра от камеры)
        Vector3 centerScreenPos = _roomCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 2f));

        // Вычисляем поворот "лицом к камере"
        Quaternion lookAtCamera = Quaternion.LookRotation(centerScreenPos - _roomCamera.transform.position);

        // Анимация: летит в центр + увеличивается + разворачивается к игроку
        Sequence seq = DOTween.Sequence();
        seq.Join(transform.DOMove(centerScreenPos, 0.6f).SetEase(Ease.OutBack));
        seq.Join(transform.DOScale(_worldScale * 1.5f, 0.6f)); // Используем МИРОВОЙ масштаб
        seq.Join(transform.DORotateQuaternion(lookAtCamera, 0.6f));

        seq.OnComplete(() =>
        {
            CurrentState = ItemState.Inspecting;
            if (_collider != null) _collider.enabled = true;
            _manager.OnItemPickedUp();
        });
    }

    public void FlyAwayAndDestroy()
    {
        if (CurrentState != ItemState.Inspecting) return;

        CurrentState = ItemState.FlyingAway;
        if (_collider != null) _collider.enabled = false;

        // 🔑 ЦЕЛЬ: ровно позиция камеры (влетает прямо в "глаз" игрока)
        Vector3 flyToCameraPos = _roomCamera.transform.position;

        Sequence seq = DOTween.Sequence();

        // 1) Летит к камере и РАСТЕТ (эффект "летит прямо на тебя")
        seq.Append(transform.DOMove(flyToCameraPos, 0.5f).SetEase(Ease.InQuad));
        seq.Join(transform.DOScale(_worldScale * 3f, 0.5f)); // увеличиваем в 3 раза!

        // 2) В самом конце — мгновенно схлопывается в точку
        seq.Append(transform.DOScale(Vector3.zero, 0.1f));

        seq.OnComplete(() =>
        {
            CurrentInspectedItem = null;
            _manager.OnItemDestroyed(this); 
            Destroy(gameObject);
        });
    }

    private void Update()
    {
        // Вращение мышью в режиме осмотра
        if (CurrentState == ItemState.Inspecting)
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");

            // Вращаем вокруг МИРОВЫХ осей камеры (объект уже откреплен от родителя)
            transform.Rotate(_roomCamera.transform.up, -mouseX * 10f, Space.World);
            transform.Rotate(_roomCamera.transform.right, mouseY * 10f, Space.World);
        }
    }
}