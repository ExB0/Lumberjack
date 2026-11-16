
using System;
using DG.Tweening;
using UnityEngine;

public class CartManager : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Cart _cart;

    [Tooltip("Точка разгрузки тележки")]
    [SerializeField] private Transform _unloadPoint;

    [Header("Настройки движения")]
    [SerializeField] private float _travelDuration = 3f;
    [SerializeField] private float _waitTimeAtUnload = 2f;

    private float _initialCartX;

    private bool _isProcessing;

    private Sequence _cartSequence;

    public event Action OnCartReady;

    private void Awake()
    {
        if (_cart != null)
            _initialCartX = _cart.transform.position.x;
    }

    private void OnEnable()
    {
        if (_cart != null)
            _cart.OnCartEmpty += HandleCartEmpty;
    }

    private void Start()
    {
        if (_cart == null)
        {
            Debug.LogError("[CartManager] Телега не назначена!", this);
            return;
        }

        Debug.Log("[CartManager] Телега готова к первой загрузке.");

        OnCartReady?.Invoke();
    }

    private void OnDisable()
    {
        if (_cart != null)
            _cart.OnCartEmpty -= HandleCartEmpty;

        _cartSequence?.Kill();
    }

    private void HandleCartEmpty()
    {
        if (_isProcessing)
            return;

        if (_cart == null || _unloadPoint == null)
        {
            Debug.LogError("[CartManager] Не назначены ссылки!", this);
            return;
        }

        _isProcessing = true;

        Debug.Log("[CartManager] Телега заполнена. Отправляем на разгрузку.");

        _cartSequence?.Kill();

        _cartSequence = DOTween.Sequence();

        _cartSequence.Append(
            _cart.transform.DOMoveX(
                _unloadPoint.position.x,
                _travelDuration
            ).SetEase(Ease.InOutQuad)
        );

        _cartSequence.AppendInterval(_waitTimeAtUnload);

        _cartSequence.AppendCallback(() =>
        {
            _cart.ResetCart();

            Debug.Log("[CartManager] Телега разгружена. Блоки восстановлены.");
        });

        _cartSequence.Append(
            _cart.transform.DOMoveX(
                _initialCartX,
                _travelDuration
            ).SetEase(Ease.InOutQuad)
        );

        _cartSequence.OnComplete(() =>
        {
            _isProcessing = false;

            Debug.Log("[CartManager] Телега вернулась. Готова к загрузке.");

            OnCartReady?.Invoke();
        });
    }
}
