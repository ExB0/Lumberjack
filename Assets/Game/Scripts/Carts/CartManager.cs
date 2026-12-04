using System;
using Audio;
using DG.Tweening;
using UnityEngine;

namespace Carts
{
    public class CartManager : MonoBehaviour
    {
        [SerializeField] private Cart _cart;
        [SerializeField] private Transform _unloadPoint;
        [SerializeField] private Voiceover _voiceover;
        [SerializeField] private float _travelDuration = 3f;
        [SerializeField] private float _waitTimeAtUnload = 2f;

        private float _initialCartX;
        private bool _isProcessing;
        private Sequence _cartSequence;

        public event Action BecameReady;

        private void Awake()
        {
            CaptureInitialCartPosition();
        }

        private void Start()
        {
            if (_cart == null)
            {
                Debug.LogError("[CartManager] Телега не назначена!", this);
                return;
            }

            BecameReady?.Invoke();
        }

        private void OnEnable()
        {
            if (_cart != null)
            {
                _cart.Emptied += OnCartEmptied;
            }
        }

        private void OnDisable()
        {
            if (_cart != null)
            {
                _cart.Emptied -= OnCartEmptied;
            }

            KillSequence();
        }

        private void CaptureInitialCartPosition()
        {
            if (_cart != null)
            {
                _initialCartX = _cart.transform.position.x;
            }
        }

        private void OnCartEmptied()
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

            KillSequence();
            _cartSequence = BuildSequence();
        }

        private Sequence BuildSequence()
        {
            Sequence sequence = DOTween.Sequence();

            PlayVoiceover();
            sequence.Append(MoveCartXTo(_unloadPoint.position.x));

            sequence.AppendInterval(_waitTimeAtUnload);
            sequence.AppendCallback(OnArrivedAtUnload);

            PlayVoiceover();
            sequence.Append(MoveCartXTo(_initialCartX));

            sequence.OnComplete(OnReturnedHome);

            return sequence;
        }

        private Tween MoveCartXTo(float targetX)
        {
            return _cart.transform.DOMoveX(targetX, _travelDuration).SetEase(Ease.InOutQuad);
        }

        private void OnArrivedAtUnload()
        {
            _cart.ResetCart();
            StopVoiceover();
        }

        private void OnReturnedHome()
        {
            _isProcessing = false;
            BecameReady?.Invoke();
            StopVoiceover();
        }

        private void PlayVoiceover()
        {
            if (_voiceover != null)
            {
                _voiceover.Play();
            }
        }

        private void StopVoiceover()
        {
            if (_voiceover != null)
            {
                _voiceover.Stop();
            }
        }

        private void KillSequence()
        {
            _cartSequence?.Kill();
        }
    }
}