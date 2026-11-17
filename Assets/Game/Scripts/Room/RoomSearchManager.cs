using System.Collections;
using System.Collections.Generic; // Обязательно для работы List
using UnityEngine;

public class RoomSearchManager : MonoBehaviour
{
    [Header("Камеры")]
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private Camera _roomCamera;

    [Header("Игрок")]
    [SerializeField] private MonoBehaviour[] _playerScriptsToDisable;
    [SerializeField] private GameObject _playerModel;

    [Header("Предметы для поиска")]
    [SerializeField] private FindableItem[] _itemsToFind;

    // 🔑 Внутренний список для отслеживания оставшихся предметов
    private List<FindableItem> _activeItems = new List<FindableItem>();

    private int _itemsFoundCount = 0;
    private bool _isSearching = false;

    private void Start()
    {
        // Заполняем список из массива, заданного в инспекторе
        _activeItems.AddRange(_itemsToFind);

        foreach (var item in _activeItems)
        {
            item.Setup(this, _roomCamera);
        }

        //_roomCamera.gameObject.SetActive(false);
    }

    public void StartSearch()
    {
        if (_isSearching) return;
        _isSearching = true;
        _itemsFoundCount = 0;

        _mainCamera.gameObject.SetActive(false);
        _roomCamera.gameObject.SetActive(true);

        foreach (var script in _playerScriptsToDisable)
        {
            script.enabled = false;
        }

        if (_playerModel != null) _playerModel.SetActive(false);
    }

    public void OnItemPickedUp()
    {
        _itemsFoundCount++;
        Debug.Log($"Найдено: {_itemsFoundCount} из {_itemsToFind.Length}");
    }

    // 🔑 ОБНОВЛЕННЫЙ МЕТОД: теперь принимает сам предмет
    public void OnItemDestroyed(FindableItem destroyedItem)
    {
        // Удаляем предмет из списка активных
        if (_activeItems.Contains(destroyedItem))
        {
            _activeItems.Remove(destroyedItem);
        }

        Debug.Log($"Предмет удален. Осталось предметов: {_activeItems.Count}");

        // Если список пуст — все предметы уничтожены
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
        gameObject.SetActive(false);
        //_roomCamera.gameObject.SetActive(false);
        _mainCamera.gameObject.SetActive(true);

        foreach (var script in _playerScriptsToDisable)
        {
            script.enabled = true;
        }

        if (_playerModel != null) _playerModel.SetActive(true);
    }
}