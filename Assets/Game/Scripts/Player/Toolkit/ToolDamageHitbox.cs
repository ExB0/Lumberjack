using GameResources;
using UnityEngine;

namespace Player.Toolkit
{
    /// <summary>Forwards resource contacts from a weapon collider during its hit window.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ToolDamageHitbox : MonoBehaviour
    {
        [SerializeField] private Collider _hitCollider;

        private Harvester _harvester;
        private Helper.Helper _helper;
        private bool _isHitWindowOpen;

        private void Awake()
        {
            if (_hitCollider == null)
                _hitCollider = GetComponent<Collider>();

            _harvester = GetComponentInParent<Harvester>();
            _helper = GetComponentInParent<Helper.Helper>();

            if (_hitCollider != null)
                _hitCollider.isTrigger = true;

            if (_harvester == null && _helper == null)
            {
                Debug.LogError($"{nameof(ToolDamageHitbox)} on {name} could not find a parent harvester.", this);
            }
        }

        public void SetHitWindow(bool isOpen)
        {
            _isHitWindowOpen = isOpen;
        }

        private void OnTriggerEnter(Collider other)
        {
            TryReportResourceContact(other);
        }

        private void FixedUpdate()
        {
            if (!_isHitWindowOpen || _hitCollider == null || !_hitCollider.enabled)
                return;

            Bounds bounds = _hitCollider.bounds;
            Collider[] overlaps = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            foreach (Collider overlap in overlaps)
                TryReportResourceContact(overlap, true);
        }

        private void TryReportResourceContact(Collider other)
        {
            TryReportResourceContact(other, false);
        }

        private void TryReportResourceContact(Collider other, bool verifyOverlap)
        {
            if (!_isHitWindowOpen || (_harvester == null && _helper == null) || other == null)
                return;

            Resource resource = other.GetComponentInParent<Resource>();
            if (resource == null)
                return;

            if (verifyOverlap && !Physics.ComputePenetration(
                    _hitCollider,
                    _hitCollider.transform.position,
                    _hitCollider.transform.rotation,
                    other,
                    other.transform.position,
                    other.transform.rotation,
                    out _,
                    out _))
            {
                return;
            }

            if (_harvester != null)
                _harvester.TryApplyToolDamage(this, resource);
            else
                _helper.TryApplyToolDamage(this, resource);
        }
    }
}
