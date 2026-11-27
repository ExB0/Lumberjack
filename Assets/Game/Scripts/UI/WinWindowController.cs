using GameManagers;
using Levels;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using YG;

namespace UI
{
    // Handle the mentor shortcut before the EventSystem submits a selected button with Space.
    [DefaultExecutionOrder(-1)]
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

        private void Update()
        {
            if (!LevelProgressService.MentorModeEnabled || _winWindow.activeSelf ||
                !Input.GetKeyDown(KeyCode.Space) || SceneManager.GetActiveScene().buildIndex <= 0)
            {
                return;
            }

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            Show();

            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayWinSound();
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

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            Instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hide();
        }
    }
}
