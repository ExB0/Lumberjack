using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class TestSceneLoader : MonoBehaviour
{
    [Tooltip("Сцена для автозагрузки. Выберите из списка!")]
    [SerializeField] private string _sceneToLoad = "";

    [Tooltip("Задержка перед загрузкой, чтобы MainMenu успел прогрузить сохранения и звуки")]
    [SerializeField] private float _delay = 0.5f;

    private void Start()
    {
        // Если сцена не выбрана, ничего не делаем (игра идет как обычно)
        if (string.IsNullOrEmpty(_sceneToLoad)) return;

        StartCoroutine(LoadSceneRoutine());
    }

    private IEnumerator LoadSceneRoutine()
    {
        Debug.Log($"<color=yellow>[TEST] Автозагрузка сцены: {_sceneToLoad} через {_delay} сек.</color>");
        yield return new WaitForSeconds(_delay);

        SceneManager.LoadScene(_sceneToLoad);
    }
}