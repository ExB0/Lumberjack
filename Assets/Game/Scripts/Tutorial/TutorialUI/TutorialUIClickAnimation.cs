using DG.Tweening;
using UnityEngine;

namespace Tutorial.TutorialUI
{
    public class TutorialUIClickAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _pressedScale = 0.85f;
        [SerializeField, Min(0.01f)] private float _pressDuration = 0.12f;
        [SerializeField, Min(0f)] private float _interval = 0.7f;

        private Vector3 _initialScale;
        private Sequence _clickSequence;

        private void Awake()
        {
            _initialScale = transform.localScale;
        }

        private void OnEnable()
        {
            Play();
        }

        private void OnDisable()
        {
            Stop();
        }

        public void Play()
        {
            Stop();

            _clickSequence = DOTween.Sequence()
                .Append(transform.DOScale(_initialScale * _pressedScale, _pressDuration))
                .Append(transform.DOScale(_initialScale, _pressDuration))
                .AppendInterval(_interval)
                .SetLoops(-1, LoopType.Restart)
                .SetLink(gameObject);
        }

        public void Stop()
        {
            if (_clickSequence != null && _clickSequence.IsActive())
            {
                _clickSequence.Kill();
            }

            _clickSequence = null;
            transform.localScale = _initialScale;
        }
    }
}
