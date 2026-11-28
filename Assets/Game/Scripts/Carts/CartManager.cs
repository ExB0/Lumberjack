using System;
using Audio;
using DG.Tweening;
using UnityEngine;

namespace Carts
{
    public class CartManager : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private Cart _cart;

        [Tooltip("Точка разгрузки тележки")]
        [SerializeField] private Transform _unloadPoint;
        [SerializeField] private Voiceover _voiceover;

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
            {
                _initialCartX = _cart.transform.position.x;
            }
        }

        private void OnEnable()
        {
            if (_cart != null)
            {
                _cart.OnCartEmpty += HandleCartEmpty;
            }
        }

        private void Start()
        {
            if (_cart == null)
            {
                Debug.LogError("[CartManager] Телега не назначена!", this);
                return;
            }

            OnCartReady?.Invoke();
        }

        private void OnDisable()
        {
            if (_cart != null)
            {
                _cart.OnCartEmpty -= HandleCartEmpty;
            }

            _cartSequence?.Kill();
        }

        private void HandleCartEmpty()
        {
            if (_isProcessing)
            {
                return;
            }

            if (_cart == null || _unloadPoint == null)
            {
                Debug.LogError("[CartManager] Не назначены ссылки!", this);
                return;
            }

            _isProcessing = true;

            _cartSequence?.Kill();

            _cartSequence = DOTween.Sequence();

            if (_voiceover != null)
            {
                _voiceover.Play();
            }

            _cartSequence.Append(
                _cart.transform.DOMoveX(
                    _unloadPoint.position.x,
                    _travelDuration
                ).SetEase(Ease.InOutQuad));

            _cartSequence.AppendInterval(_waitTimeAtUnload);

            _cartSequence.AppendCallback(() =>
            {
                _cart.ResetCart();

                if (_voiceover != null)
                {
                    _voiceover.Stop();
                }
            });

            if (_voiceover != null)
            {
                _voiceover.Play();
            }

            _cartSequence.Append(
                _cart.transform.DOMoveX(
                    _initialCartX,
                    _travelDuration
                ).SetEase(Ease.InOutQuad));

            _cartSequence.OnComplete(() =>
            {
                _isProcessing = false;

                OnCartReady?.Invoke();

                if (_voiceover != null)
                {
                    _voiceover.Stop();
                }
            });
        }
    }
}
