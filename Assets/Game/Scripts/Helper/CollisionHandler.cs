using System;
using Animations;
using UnityEngine;

namespace Helper
{
    public class CollisionHandler : MonoBehaviour
    {
        private ScaleDecreaser _scaleDecreaser;

        public event Action OnTargetHit;

        public ScaleDecreaser ScaleDecreaser => _scaleDecreaser;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.TryGetComponent(out ScaleDecreaser scaleDecreaser))
            {
                if (scaleDecreaser == null)
                {
                    return;
                }

                if (_scaleDecreaser != null)
                {
                    return;
                }

                _scaleDecreaser = scaleDecreaser;

                OnTargetHit?.Invoke();
            }
        }

        public void ResetCurrentScaleDecreaser()
        {
            _scaleDecreaser = null;
        }
    }
}
