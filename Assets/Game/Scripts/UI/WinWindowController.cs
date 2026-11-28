using UnityEngine;
using UnityEngine.SceneManagement;
using YG;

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
            YG2.SetModalPause(this, _winWindow.activeSelf);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            YG2.SetModalPause(this, false);
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
        }

        public void Show()
        {
            YG2.SetModalPause(this, true);
            _winWindow.SetActive(true);
        }

        public void Hide()
        {
            _winWindow.SetActive(false);
            YG2.SetModalPause(this, false);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hide();
        }
    }
}
