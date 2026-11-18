using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YG;
using Player;
using Levels;

public class RoomSearchManager : MonoBehaviour
{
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
    [Tooltip("Сколько денег начислить за прохождение комнаты")]
    [SerializeField] private int _moneyReward = 50;

    [Header("Предметы для поиска")]
    [SerializeField] private FindableItem[] _itemsToFind;

    private List<FindableItem> _activeItems;
    private bool _isSearching = false;

    private void Awake()
    {
        _activeItems = new();

        //if (YG2.saves.CanBurnHay == false)
        //{
        //    _target.gameObject.SetActive(false);
        //}
    }

    private void Start()
    {
        _activeItems.AddRange(_itemsToFind);

        foreach (var item in _activeItems)
        {
            item.Setup(this, _roomCamera);
        }

        //if (!YG2.saves.CanOpenDoor)
        //{
        //    _bridge.SetActive(false);
        //}
        //else
        //{
        //    _bridge.SetActive(true);
        //}

        _bridge.SetActive(true);
    }

    private void OnDisable()
    {
        //if (YG2.saves.CanOpenDoor)
        //{
        //    _bridge.SetActive(true);
        //    _price.gameObject.SetActive(true);
        //}

        //_bridge.SetActive(true);
        //_price.gameObject.SetActive(true);
    }

    public void StartSearch()
    {
        if (_isSearching) return;
        _isSearching = true;

        _roomCamera.gameObject.SetActive(true);
        _mainCamera.gameObject.SetActive(false);

        foreach (var script in _playerScriptsToDisable)
        {
            script.enabled = false;
        }

        if (_playerModel != null)
            _playerModel.SetActive(false);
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

    private IEnumerator EndSearchRoutine()
    {
        yield return new WaitForSeconds(0.5f);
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

        //YG2.saves.CanOpenDoor = true;
        YG2.SaveProgress();

        _mainCamera.gameObject.SetActive(true);

        foreach (var script in _playerScriptsToDisable)
        {
            script.enabled = true;
        }

        if (_playerModel != null)
            _playerModel.SetActive(true);

        gameObject.SetActive(false);
    }
}