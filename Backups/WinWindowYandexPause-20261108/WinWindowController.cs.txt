using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    public class WinWindowController : MonoBehaviour
    {
        [SerializeField] private GameObject _winWindow;

        public static WinWindowController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Hide();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public void Show()
        {
            _winWindow.SetActive(true);
        }

        public void Hide()
        {
            _winWindow.SetActive(false);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hide();
        }
    }
}