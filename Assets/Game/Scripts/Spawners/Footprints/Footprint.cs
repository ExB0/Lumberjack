using System;
using System.Collections;
using UnityEngine;

namespace Spawners.Footprints
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Footprint : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Action<Footprint> _returnToPool;
        private Coroutine _lifetimeRoutine;

        private void Awake() =>
            _renderer = GetComponent<SpriteRenderer>();

        public void SetPoolReturnCallback(Action<Footprint> callback) =>
            _returnToPool = callback;

        public void Show(Sprite sprite, Vector3 position, Quaternion rotation, float scale, Color color, float lifetime)
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            _renderer.sprite = sprite;
            _renderer.color = color;
            transform.SetParent(null, true);
            transform.localScale = Vector3.one * scale;

            Vector3 spriteCenterOffset = rotation * (sprite.bounds.center * scale);

            transform.SetPositionAndRotation(position - spriteCenterOffset, rotation);
            _lifetimeRoutine = StartCoroutine(FadeAndReturn(color, lifetime));
        }

        public void ResetForPool()
        {
            if (_lifetimeRoutine != null)
            {
                StopCoroutine(_lifetimeRoutine);
                _lifetimeRoutine = null;
            }

            gameObject.SetActive(false);
        }

        private IEnumerator FadeAndReturn(Color initialColor, float lifetime)
        {
            float elapsed = 0f;

            while (elapsed < lifetime)
            {
                elapsed += Time.deltaTime;
                Color color = initialColor;
                color.a *= 1f - Mathf.Clamp01(elapsed / lifetime);
                _renderer.color = color;
                yield return null;
            }

            _lifetimeRoutine = null;
            _returnToPool?.Invoke(this);
        }
    }
}
