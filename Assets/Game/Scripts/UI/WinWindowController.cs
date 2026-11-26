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

        private bool _pausedByWindow;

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
            _winWindow.SetActive(true);

            if (!YG2.isPauseGame)
            {
                _pausedByWindow = true;
                // Keep the victory sound and window buttons available while gameplay is paused.
                YG2.PauseGame(true, editTimeScale: true, editAudioPause: false,
                    editCursor: true, editEventSystem: false);
            }
        }

        public void Hide()
        {
            _winWindow.SetActive(false);

            if (_pausedByWindow)
            {
                _pausedByWindow = false;
                YG2.PauseGame(false);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Hide();
        }
    }
}
