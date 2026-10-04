using Spawners;
using UnityEngine;

namespace Player
{
    public class UnloadingAreaImpacter : MonoBehaviour
    {
        [SerializeField] private RewardPool _rewardPool;

        private Collector _collector;
        private PlayerWallet _playerWallet;

        public BackpackStacks BackpackStacks => _collector.BackpackStacks;

        public PlayerWallet PlayerWallet => _playerWallet;

        public RewardPool RewardPool => _rewardPool;

        private void Awake()
        {
            _collector = GetComponentInChildren<Collector>();
            _playerWallet = GetComponentInChildren<PlayerWallet>();

            if (_playerWallet == null)
            {
                Debug.Log("PlayerWallet == null");
            }

            if (_collector == null)
            {
                Debug.Log("Collector == null");
            }
        }
    }
}