using DG.Tweening;
using UnityEngine;

public class CartManager : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Cart _cart;

    [Tooltip("Точка по X, куда тележка должна уехать для разгрузки/обновления")]
    [SerializeField] private Transform _unloadPoint;

    [Header("Настройки движения")]
    [SerializeField] private float _travelDuration = 3f;
    [SerializeField] private float _waitTimeAtUnload = 2f;

    private float _initialCartX;
    private bool _isProcessing = false;

    private void Awake()
    {
        if (_cart != null)
        {
            // Запоминаем только координату X для возврата
            _initialCartX = _cart.transform.position.x;
        }
    }

    private void Start()
    {
        HandleCartEmpty();
    }

    private void OnEnable()
    {
        if (_cart != null)
            _cart.OnCartEmpty += HandleCartEmpty;
    }

    private void OnDisable()
    {
        if (_cart != null)
            _cart.OnCartEmpty -= HandleCartEmpty;
    }

    private void HandleCartEmpty()
    {
        if (_isProcessing) return;
        _isProcessing = true;

        Debug.Log("[CartManager] Тележка опустела. Уезжаем на разгрузку.");

        Sequence sequence = DOTween.Sequence();

        // 1. Едем в точку разгрузки (только по оси X)
        sequence.Append(_cart.transform.DOMoveX(_unloadPoint.position.x, _travelDuration).SetEase(Ease.InOutQuad));

        // 2. Ждем на точке разгрузки
        sequence.AppendInterval(_waitTimeAtUnload);

        // 3. Выполняем сброс данных тележки
        sequence.AppendCallback(() =>
        {
            _cart.ResetCart();
            Debug.Log("[CartManager] Тележка обновлена.");
        });

        // 4. Едем обратно на стартовую позицию (только по оси X)
        // Ждем _moveDuration из Cart, так как ResetCart тоже запускает анимацию
        sequence.AppendInterval(_cart.GetComponent<Cart>().GetType() != null ? 0.5f : 0f);
        sequence.Append(_cart.transform.DOMoveX(_initialCartX, _travelDuration).SetEase(Ease.InOutQuad));

        // 5. Завершаем процесс
        sequence.OnComplete(() =>
        {
            _isProcessing = false;
            Debug.Log("[CartManager] Тележка вернулась на место.");
        });
    }
}