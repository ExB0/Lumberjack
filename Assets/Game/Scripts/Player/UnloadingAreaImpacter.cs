using UnityEngine;

namespace Player
{
    public class UnloadingAreaImpacter : MonoBehaviour
    {
        private Collector _collector;

        public BackpackStacks BackpackStacks => _collector.BackpackStacks;

        private void Awake()
        {
            _collector = GetComponentInChildren<Collector>();
        }
    }
}