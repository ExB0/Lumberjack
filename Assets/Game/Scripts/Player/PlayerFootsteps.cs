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
        private const int GroundHitBufferCapacity = 16;
        private const float FootTravelThresholdSquared = 0.0004f;
        private const float MinimumVolumeMultiplier = 0.92f;
        private const float MinimumGroundNormalUp = 0.5f;

        private readonly RaycastHit[] _hits = new RaycastHit[GroundHitBufferCapacity];

        [SerializeField] private LayerMask _groundLayers;
        [SerializeField]
        [Min(0.01f)]
        private float _rayHeight = 0.6f;
        [SerializeField]
        [Min(0.01f)]
        private float _rayDistance = 1.8f;
        private Mover _mover;
        private FootstepProfile _previousProfile;
        private int _previousClip = -1;
        private Vector3 _lastStepPosition;

        public void PlayStep()
        {
            if (!isActiveAndEnabled || SoundManager.Instance == null || !_mover.IsMoving ||
                Time.timeScale <= 0f || AudioListener.pause)
            {
                return;
            }

            Vector3 travel = transform.position - _lastStepPosition;
            travel.y = 0f;

            if (travel.sqrMagnitude < FootTravelThresholdSquared)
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
                clip,
                profile.Volume * Random.Range(MinimumVolumeMultiplier, 1f),
                profile.RandomPitch);
        }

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

        private FootstepProfile FindSurface()
        {
            int count = Physics.RaycastNonAlloc(
                transform.position + (Vector3.up * _rayHeight),
                Vector3.down,
                _hits,
                _rayDistance,
                _groundLayers,
                QueryTriggerInteraction.Ignore);

            float nearestDistance = float.MaxValue;
            Collider nearest = null;

            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];

                if (hit.transform.IsChildOf(transform) || hit.normal.y < MinimumGroundNormalUp ||
                    hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                nearest = hit.collider;
            }

            var surface = nearest != null ? nearest.GetComponentInParent<FootstepSurface>() : null;
            return surface != null ? surface.Profile : null;
        }
    }
}