using UnityEngine;
using UnityEngine.UI;
using Interfaces;

namespace Tutorial.TravelTrack
{
    public sealed class TravelTrack : MonoBehaviour, ITravelTrack
    {
        [SerializeField] private Image _progress;

        [Tooltip("Скорость сглаживания fillAmount (единиц в секунду)")]
        [SerializeField] private float _smoothingSpeed = 3f;

        public float Current => _progress != null ? _progress.fillAmount : 0f;

        private void Awake()
        {
            if (_progress == null)
            {
                _progress = GetComponent<Image>();
            }
        }

        public void SetTarget(float normalizedProgress, float deltaTime)
        {
            float target = Mathf.Clamp01(normalizedProgress);
            _progress.fillAmount = Mathf.MoveTowards(
                _progress.fillAmount,
                target,
                deltaTime * _smoothingSpeed);
        }

        public void SetImmediate(float normalizedProgress)
        {
            _progress.fillAmount = Mathf.Clamp01(normalizedProgress);
        }
    }
}