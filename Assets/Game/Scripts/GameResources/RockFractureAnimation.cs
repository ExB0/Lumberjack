using System;
using DG.Tweening;
using UnityEngine;

namespace GameResources
{
    internal sealed class RockFractureAnimation
    {
        private const float MinimumFragmentSpread = 0.16f;
        private const float FragmentSpreadRadiusMultiplier = 0.6f;
        private const float MinimumFragmentDirectionSquared = 0.01f;
        private const float FallbackFragmentSpacingDegrees = 120f;
        private const float FragmentSinkOffset = 0.04f;
        private const float FragmentYawStep = 8f;
        private const float FragmentTiltDegrees = 18f;
        private const float FragmentAnimationDuration = 0.4f;
        private const float FragmentArcHeight = 0.09f;
        private const float MinimumPostFracturePause = 0.2f;
        private readonly Transform _owner;
        private readonly GameObject _prefab;
        private readonly MeshRenderer[] _originalRenderers;
        private readonly bool[] _originalEnabled;

        private GameObject _fragments;
        private ParticleSystem _dust;
        private Vector3[] _positions;
        private Quaternion[] _rotations;

        internal RockFractureAnimation(Transform owner, GameObject prefab)
        {
            _owner = owner;
            _prefab = prefab;
            _originalRenderers = owner.GetComponentsInChildren<MeshRenderer>(true);
            _originalEnabled = new bool[_originalRenderers.Length];

            for (int i = 0; i < _originalRenderers.Length; i++)
            {
                _originalEnabled[i] = _originalRenderers[i].enabled;
            }
        }

        internal void Reset()
        {
            for (int i = 0; i < _originalRenderers.Length; i++)
            {
                if (_originalRenderers[i] != null)
                {
                    _originalRenderers[i].enabled = _originalEnabled[i];
                }
            }

            if (_fragments == null)
            {
                return;
            }

            if (_dust != null)
            {
                _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            _fragments.SetActive(false);

            for (int i = 0; i < _positions.Length; i++)
            {
                _fragments.transform.GetChild(i).SetLocalPositionAndRotation(_positions[i], _rotations[i]);
            }
        }

        internal Tween Play(float pause, Action onComplete)
        {
            if (_prefab == null)
            {
                return DOVirtual.DelayedCall(Mathf.Max(0f, pause), () => onComplete?.Invoke(), false)
                                .SetRecyclable(false);
            }

            EnsureFragments();
            Reset();

            foreach (MeshRenderer renderer in _originalRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }

            _fragments.SetActive(true);

            if (_dust != null)
            {
                _dust.Play(true);
            }

            Sequence sequence = DOTween.Sequence().SetRecyclable(false);
            float radius = 0f;

            foreach (Vector3 position in _positions)
            {
                radius = Mathf.Max(radius, new Vector2(position.x, position.z).magnitude);
            }

            float spread = Mathf.Max(MinimumFragmentSpread, radius * FragmentSpreadRadiusMultiplier);

            for (int i = 0; i < _positions.Length; i++)
            {
                Transform chunk = _fragments.transform.GetChild(i);
                Vector3 start = _positions[i];
                Vector3 direction = new Vector3(start.x, 0f, start.z).normalized;

                if (direction.sqrMagnitude < MinimumFragmentDirectionSquared)
                {
                    direction = Quaternion.Euler(0f, i * FallbackFragmentSpacingDegrees, 0f) * Vector3.forward;
                }

                Vector3 end = start + (direction * spread) - (Vector3.up * FragmentSinkOffset);
                Quaternion startRotation = _rotations[i];
                Quaternion rotation = startRotation * Quaternion.Euler(
                    direction.z * FragmentTiltDegrees,
                    (i - 1) * FragmentYawStep,
                    -direction.x * FragmentTiltDegrees);

                sequence.Join(
                    DOVirtual.Float(
                        0f,
                        1f,
                        FragmentAnimationDuration,
                        progress =>
                {
                    chunk.localPosition = Vector3.Lerp(start, end, progress) +
                        (Vector3.up * (Mathf.Sin(progress * Mathf.PI) * FragmentArcHeight));
                    chunk.localRotation = Quaternion.Slerp(startRotation, rotation, progress);
                }).SetEase(Ease.OutCubic));
            }

            sequence.AppendInterval(Mathf.Max(MinimumPostFracturePause, pause));
            sequence.OnComplete(() => onComplete?.Invoke());
            return sequence;
        }

        private void EnsureFragments()
        {
            if (_fragments != null)
            {
                return;
            }

            _fragments = UnityEngine.Object.Instantiate(_prefab, _owner, false);
            _dust = _fragments.GetComponent<ParticleSystem>();
            _positions = new Vector3[_fragments.transform.childCount];
            _rotations = new Quaternion[_positions.Length];

            for (int i = 0; i < _positions.Length; i++)
            {
                Transform chunk = _fragments.transform.GetChild(i);
                _positions[i] = chunk.localPosition;
                _rotations[i] = chunk.localRotation;
            }
        }
    }
}