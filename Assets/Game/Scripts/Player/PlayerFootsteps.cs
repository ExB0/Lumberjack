using Audio;
using Controller;
using GameManagers;
using UnityEngine;

namespace Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Mover))]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private LayerMask _groundLayers;
        [SerializeField, Min(0.01f)] private float _rayHeight = 0.6f;
        [SerializeField, Min(0.01f)] private float _rayDistance = 1.8f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private Mover _mover;
        private FootstepProfile _previousProfile;
        private int _previousClip = -1;
        private Vector3 _lastStepPosition;

        private void Awake()
        {
            _mover = GetComponent<Mover>();
        }

        private void OnEnable()
        {
            _lastStepPosition = transform.position;
            _previousProfile = null;
            _previousClip = -1;
        }

        private void OnDisable()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.StopFootstepSound();
            }
        }

        public void PlayStep()
        {
            if (!isActiveAndEnabled || SoundManager.Instance == null || !_mover.IsMoving ||
                Time.timeScale <= 0f || AudioListener.pause)
                return;

            Vector3 travel = transform.position - _lastStepPosition;
            travel.y = 0f;
            if (travel.sqrMagnitude < 0.0004f)
            {
                return;
            }

            FootstepProfile profile = FindSurface();
            if (profile == null)
            {
                return;
            }

            if (profile != _previousProfile)
            {
                _previousClip = -1;
            }

            AudioClip clip = profile.ChooseClip(ref _previousClip);
            if (clip == null)
            {
                return;
            }

            _lastStepPosition = transform.position;
            _previousProfile = profile;
            SoundManager.Instance.PlayFootstepSound(
                clip, profile.Volume * Random.Range(0.92f, 1f), profile.RandomPitch);
        }

        private FootstepProfile FindSurface()
        {
            int count = Physics.RaycastNonAlloc(
                transform.position + Vector3.up * _rayHeight, Vector3.down,
                _hits, _rayDistance, _groundLayers, QueryTriggerInteraction.Ignore);

            float nearestDistance = float.MaxValue;
            Collider nearest = null;
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.transform.IsChildOf(transform) || hit.normal.y < 0.5f ||
                    hit.distance >= nearestDistance)
                    continue;

                nearestDistance = hit.distance;
                nearest = hit.collider;
            }

            var surface = nearest != null ? nearest.GetComponentInParent<FootstepSurface>() : null;
            return surface != null ? surface.Profile : null;
        }
    }
}
