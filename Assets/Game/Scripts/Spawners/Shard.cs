using System;
using System.Collections;
using UnityEngine;

namespace Spawners
{
    [RequireComponent(typeof(Rigidbody))]
    public class Shard : MonoBehaviour
    {
        private const float SpawnTorque = 8f;
        private const float MinimumGroundNormalDot = 0.5f;

        [SerializeField]
        [Min(0f)]
        private float _colliderEnableDelay = 0.15f;

        private Rigidbody _rigidbody;
        private Coroutine _lifetimeRoutine;
        private Coroutine _colliderEnableRoutine;
        private Collider[] _colliders;
        private Collider[] _ignoredColliders;
        private Action<Shard> _returnToPool;
        private Collider _collider;
        private bool _colliderWasTrigger;

        public void Launch(
            Vector3 initialVelocity,
            float lifetime,
            Collider[] collidersToIgnore,
            Action<Shard> returnToPool)
        {
            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody>();
            }

            _returnToPool = returnToPool;

            RestoreColliderState();
            SetCollidersEnabled(false);
            SetIgnoredColliders(collidersToIgnore, true);

            _rigidbody.useGravity = true;

            StopMotion(isKinematic: false);

            _rigidbody.AddForce(initialVelocity, ForceMode.VelocityChange);
            _rigidbody.AddTorque(UnityEngine.Random.insideUnitSphere * SpawnTorque, ForceMode.VelocityChange);

            RestartRoutine(ref _colliderEnableRoutine, EnableCollidersAfterDelay());
            RestartRoutine(ref _lifetimeRoutine, ReturnAfterDelay(Mathf.Max(0f, lifetime)));
        }

        public void ResetForPool()
        {
            StopRoutine(ref _lifetimeRoutine);
            StopRoutine(ref _colliderEnableRoutine);

            _returnToPool = null;

            SetIgnoredColliders(_ignoredColliders, false);

            _ignoredColliders = null;

            RestoreColliderState();
            StopMotion(isKinematic: true);
            SetCollidersEnabled(false);
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _colliderWasTrigger = _collider != null && _collider.isTrigger;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_rigidbody == null || _rigidbody.isKinematic)
            {
                return;
            }

            foreach (ContactPoint contact in collision.contacts)
            {
                if (Vector3.Dot(contact.normal, Vector3.up) < MinimumGroundNormalDot)
                {
                    continue;
                }

                StopMotion(isKinematic: true);

                if (_collider != null)
                {
                    _collider.isTrigger = true;
                }

                return;
            }
        }

        private IEnumerator EnableCollidersAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_colliderEnableDelay);

            _colliderEnableRoutine = null;

            SetCollidersEnabled(true);
            SetIgnoredColliders(_ignoredColliders, true);
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            if (_colliders == null)
            {
                _colliders = GetComponentsInChildren<Collider>(true);
            }

            foreach (Collider shardCollider in _colliders)
            {
                if (shardCollider != null)
                {
                    shardCollider.enabled = isEnabled;
                }
            }
        }

        private void SetIgnoredColliders(Collider[] colliders, bool ignore)
        {
            if (colliders == null || _colliders == null)
            {
                return;
            }

            foreach (Collider shardCollider in _colliders)
            {
                if (shardCollider == null)
                {
                    continue;
                }

                foreach (Collider otherCollider in colliders)
                {
                    if (otherCollider != null && otherCollider != shardCollider)
                    {
                        Physics.IgnoreCollision(shardCollider, otherCollider, ignore);
                    }
                }
            }

            if (ignore)
            {
                _ignoredColliders = colliders;
            }
        }

        private void RestoreColliderState()
        {
            if (_collider != null)
            {
                _collider.isTrigger = _colliderWasTrigger;
            }
        }

        private void StopMotion(bool isKinematic)
        {
            if (_rigidbody == null)
            {
                return;
            }

            if (_rigidbody.isKinematic)
            {
                _rigidbody.isKinematic = false;
            }

            _rigidbody.velocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.isKinematic = isKinematic;
        }

        private void RestartRoutine(ref Coroutine routine, IEnumerator enumerator)
        {
            StopRoutine(ref routine);
            routine = StartCoroutine(enumerator);
        }

        private void StopRoutine(ref Coroutine routine)
        {
            if (routine == null)
            {
                return;
            }

            StopCoroutine(routine);
            routine = null;
        }

        private IEnumerator ReturnAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            _lifetimeRoutine = null;

            Action<Shard> returnToPool = _returnToPool;
            _returnToPool = null;
            returnToPool?.Invoke(this);
        }
    }
}