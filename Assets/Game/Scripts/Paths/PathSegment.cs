using DG.Tweening;
using Unity.AI.Navigation;
using UnityEngine;

using Spawners;

namespace Paths
{
    [RequireComponent(typeof(NavMeshModifier))]
    public class PathSegment : MonoBehaviour
    {
        private const int BounceLoopCount = 2;

        [SerializeField] private Collider _surface;
        [SerializeField, Min(0f)] private float _bounceHeight = 0.15f;
        [SerializeField, Min(0.01f)] private float _bounceDuration = 0.1f;

        public bool HasSurface =>
            _surface != null &&
            _surface.enabled &&
            !_surface.isTrigger;

        private void Reset()
        {
            _surface = GetComponent<Collider>();
        }

        public Sequence CreateAnimation(
            Vector3 target,
            float fallDuration,
            ParticleSpawner landingEffect)
        {
            GetComponent<NavMeshModifier>().ignoreFromBuild = true;

            _surface.enabled = false;
            gameObject.SetActive(false);

            Sequence sequence = DOTween.Sequence();

            sequence.AppendCallback(() => gameObject.SetActive(true));

            sequence.Append(
                transform.DOMove(target, fallDuration)
                    .SetEase(Ease.InQuad));

            sequence.AppendCallback(
                () => SpawnEffect(landingEffect, target));

            Vector3 bounceTarget = target + Vector3.up * _bounceHeight;

            sequence.Append(
                transform.DOMove(bounceTarget, _bounceDuration)
                    .SetLoops(BounceLoopCount, LoopType.Yoyo));

            sequence.AppendCallback(OnLanded);

            return sequence;
        }

        private void SpawnEffect(
            ParticleSpawner spawner,
            Vector3 position)
        {
            if (spawner == null)
            {
                return;
            }

            spawner.Play(position);
        }

        private void OnLanded()
        {
            _surface.enabled = true;
        }
    }
}