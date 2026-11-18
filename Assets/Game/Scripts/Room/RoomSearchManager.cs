using System.Collections;
using System.Collections.Generic; // Обязательно для работы List
using TMPro;
using UnityEngine;
using YG;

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
    //[SerializeField] private GameObject _door;

    [Header("Предметы для поиска")]
    [SerializeField] private FindableItem[] _itemsToFind;

    private List<FindableItem> _activeItems = new ();

    private int _itemsFoundCount = 0;
    private bool _isSearching = false;

    private void Start()
    {
        _activeItems.AddRange(_itemsToFind);

        foreach (var item in _activeItems)
        {
            item.Setup(this, _roomCamera);
        }

        YG2.saves.CanOpenDoor = false;

        if (YG2.saves.CanOpenDoor == false)
        {
            _bridge.SetActive(false);
            //_door.SetActive(false);
        }
        else if (YG2.saves.CanOpenDoor)
        {
            _bridge.SetActive(true);
        }

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (YG2.saves.CanOpenDoor)
        {
            _bridge.SetActive(true);
            _price.gameObject.SetActive(true);
            //_door.SetActive(true);
        }
    }

    public void StartSearch()
    {
        if (_isSearching) return;
        _isSearching = true;
        _itemsFoundCount = 0;

        _roomCamera.gameObject.SetActive(true);
        _mainCamera.gameObject.SetActive(false);

        foreach (var script in _playerScriptsToDisable)
        {
            script.enabled = false;
        }

        if (_playerModel != null) _playerModel.SetActive(false);
    }

    public void OnItemPickedUp()
    {
        _itemsFoundCount++;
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

        YG2.saves.CanOpenDoor = true;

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