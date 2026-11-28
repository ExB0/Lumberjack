using System.Collections.Generic;
using UnityEngine;
using UnloadingArea.Trading;

namespace Player
{
    public sealed class TraderDetector : MonoBehaviour
    {
        private readonly Dictionary<Trader, HashSet<Collider>> _nearbyTraderColliders = new();

        public Trader CurrentTrader { get; private set; }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out Trader trader) || trader == null)
            {
                return;
            }

            AddTraderCollider(trader, other);
            SelectCurrentTrader();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.TryGetComponent(out Trader trader)
                || trader == null)
            {
                return;
            }

            RemoveTraderCollider(trader, other);
            SelectCurrentTrader();
        }

        private void AddTraderCollider(Trader trader, Collider collider)
        {
            if (!_nearbyTraderColliders.TryGetValue(trader, out HashSet<Collider> colliders))
            {
                colliders = new HashSet<Collider>();
                _nearbyTraderColliders.Add(trader, colliders);
            }

            colliders.Add(collider);
        }

        private void RemoveTraderCollider(Trader trader, Collider collider)
        {
            if (!TryGetNearbyColliders(trader, out HashSet<Collider> colliders))
            {
                return;
            }

            colliders.Remove(collider);
            if (colliders.Count == 0)
            {
                _nearbyTraderColliders.Remove(trader);
            }
        }

        private void SelectCurrentTrader()
        {
            if (HasCurrentTraderInRange())
            {
                return;
            }

            CurrentTrader = null;
            float closestDistance = float.PositiveInfinity;
            Vector3 position = transform.position;

            foreach (KeyValuePair<Trader, HashSet<Collider>> pair in _nearbyTraderColliders)
            {
                Trader trader = pair.Key;
                if (trader == null || pair.Value.Count == 0)
                {
                    continue;
                }

                float distance = (trader.transform.position - position).sqrMagnitude;
                if (distance >= closestDistance)
                {
                    continue;
                }

                CurrentTrader = trader;
                closestDistance = distance;
            }
        }

        private bool HasCurrentTraderInRange()
        {
            return CurrentTrader != null
                && TryGetNearbyColliders(CurrentTrader, out HashSet<Collider> colliders)
                && colliders.Count > 0;
        }

        private bool TryGetNearbyColliders(Trader trader, out HashSet<Collider> colliders)
        {
            return _nearbyTraderColliders.TryGetValue(trader, out colliders);
        }

        private void OnDisable()
        {
            CurrentTrader = null;
            _nearbyTraderColliders.Clear();
        }
    }
}
