using DG.Tweening;
using Unity.AI.Navigation;
using UnityEngine;

using Spawners;
using GameManagers;

namespace Paths
{
    [RequireComponent(typeof(NavMeshModifier))]
    public class PathSegment : MonoBehaviour
    {
        private const float MinimumColliderWidth = 0.01f;
        private const float ColliderCenterTolerance = 0.001f;

        private const int BounceLoopCount = 2;

        [SerializeField] private Collider _surface;
        [SerializeField] private AudioClip _landingClip;
        [SerializeField] private bool _includeInNavigation;
        [SerializeField] private Collider[] _landingColliders = new Collider[0];
        [SerializeField] private Vector3[] _landingEffectOffsets = new Vector3[0];
        [SerializeField, Min(0f)] private float _bounceHeight = 0.15f;
        [SerializeField, Min(0.01f)] private float _bounceDuration = 0.1f;

        public bool HasSurface =>
            _surface != null &&
            _surface.enabled &&
            !_surface.isTrigger;

        public bool HasCenteredBoxSurface =>
            _surface is BoxCollider box && box.transform == transform &&
            box.size.x > MinimumColliderWidth && box.size.y > 0f && box.size.z > 0f &&
            Mathf.Abs(box.center.x) < ColliderCenterTolerance && Mathf.Abs(box.center.z) < ColliderCenterTolerance &&
            Mathf.Abs(box.center.y + box.size.y * 0.5f) < ColliderCenterTolerance;

        private void Reset()
        {
            _surface = GetComponent<Collider>();
        }

        public Sequence CreateAnimation(
            Vector3 target,
            float fallDuration,
            ParticleSpawner landingEffect,
            bool softLanding = false)
        {
            GetComponent<NavMeshModifier>().ignoreFromBuild = true;

            SetCollisionEnabled(false);
            gameObject.SetActive(false);

            Sequence sequence = DOTween.Sequence();

            sequence.AppendCallback(() => gameObject.SetActive(true));

            sequence.Append(
                transform.DOMove(target, fallDuration)
                    .SetEase(softLanding ? Ease.OutCubic : Ease.InQuad));

            sequence.AppendCallback(
                () => SpawnEffect(landingEffect, target));

            if (softLanding)
            {
                sequence.AppendCallback(OnLanded);
                return sequence;
            }

            Vector3 bounceTarget = target + Vector3.up * _bounceHeight;

            sequence.Append(
                transform.DOMove(bounceTarget, _bounceDuration)
                    .SetLoops(BounceLoopCount, LoopType.Yoyo));

            sequence.AppendCallback(OnLanded);

            return sequence;
        }

        private void SpawnEffect(ParticleSpawner spawner, Vector3 position)
        {
            if (spawner == null)
            {
                return;
            }

            if (_landingEffectOffsets == null || _landingEffectOffsets.Length == 0)
            {
                spawner.Play(position);
                return;
            }

            foreach (Vector3 offset in _landingEffectOffsets)
            {
                spawner.Play(position + transform.TransformVector(offset));
            }
        }

        private void SetCollisionEnabled(bool value)
        {
            _surface.enabled = value;
            if (_landingColliders == null)
            {
                return;
            }

            foreach (Collider landingCollider in _landingColliders)
            {
                if (landingCollider != null)
                {
                    landingCollider.enabled = value;
                }
            }
        }

        private void OnLanded()
        {
            SetCollisionEnabled(true);
            GetComponent<NavMeshModifier>().ignoreFromBuild = !_includeInNavigation;
            if (_landingClip != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayHitSound(_landingClip);
            }
        }
    }
}
