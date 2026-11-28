using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Player;
using Levels;

namespace Room
{
    public class RoomSearchManager : MonoBehaviour
    {
        private const float SearchCompletionDelaySeconds = 0.5f;
        private readonly WaitForSeconds _searchCompletionDelay = new WaitForSeconds(SearchCompletionDelaySeconds);

        [Header("Камеры")]
        [SerializeField] private Camera _mainCamera;

        [SerializeField] private Camera _roomCamera;

        [Header("Игрок")]
        [SerializeField] private MonoBehaviour[] _playerScriptsToDisable;

        [SerializeField] private GameObject _playerModel;

        [SerializeField] private GameObject _bridge;

        [SerializeField] private TextMeshPro _price;

        [SerializeField] private LevelObjectiveTarget _target;

        [Header("Награда")]
        [Tooltip("Кошелек игрока, куда будут зачислены деньги")]
        [SerializeField] private PlayerWallet _playerWallet;

        [Tooltip("Сколько денег начислить за прох    ождение комнаты")]
        [SerializeField] private int _moneyReward = 50;

        [Header("Предметы для поиска")]
        [SerializeField] private FindableItem[] _itemsToFind;

        private List<FindableItem> _activeItems;
        private bool _isSearching = false;

        private void Awake()
        {
            _activeItems = new();
        }

        private void Start()
        {
            _activeItems.AddRange(_itemsToFind);

            foreach (var item in _activeItems)
            {
                item.Setup(this, _roomCamera);
            }

            _bridge.SetActive(true);
        }

        public void StartSearch()
        {
            if (_isSearching)
            {
                return;
            }
            _isSearching = true;

            _roomCamera.gameObject.SetActive(true);
            _mainCamera.gameObject.SetActive(false);

            foreach (var script in _playerScriptsToDisable)
            {
                script.enabled = false;
            }

            if (_playerModel != null)
            {
                _playerModel.SetActive(false);
            }
        }

        private IEnumerator EndSearchRoutine()
        {
            yield return _searchCompletionDelay;
            EndSearch();
        }

        private void EndSearch()
        {
            _isSearching = false;

            if (_playerWallet != null && _moneyReward > 0)
            {
                _playerWallet.AddMoney(_moneyReward);
            }
            else if (_playerWallet == null)
            {
                Debug.LogWarning("RoomSearchManager: Кошелек игрока не назначен в инспекторе, награда не выдана!");
            }

            _mainCamera.gameObject.SetActive(true);

            foreach (var script in _playerScriptsToDisable)
            {
                script.enabled = true;
            }

            if (_playerModel != null)
            {
                _playerModel.SetActive(true);
            }

            gameObject.SetActive(false);
        }

        public void OnItemDestroyed(FindableItem destroyedItem)
        {
            if (_activeItems.Contains(destroyedItem))
            {
                _activeItems.Remove(destroyedItem);
            }

            if (_activeItems.Count == 0)
            {
                StartCoroutine(EndSearchRoutine());
            }
        }
    }
}
