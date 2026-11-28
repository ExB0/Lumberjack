using Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Button))]
    public class LevelButtonView : MonoBehaviour
    {
        [SerializeField] private LevelDefinition _level;

        [SerializeField] private TMP_Text _numberText;

        [SerializeField] private GameObject _lockIcon;

        private Button _button;

        private void Awake()
        {
            if (EnsureButton())
            {
                _button.onClick.AddListener(OnClick);
            }
        }

        private void OnEnable()
        {
            LevelProgressService.ProgressChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            LevelProgressService.ProgressChanged -= Refresh;
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClick);
            }
        }

        public void Refresh()
        {
            if (!EnsureButton())
            {
                return;
            }

            bool isUnlocked = _level != null &&
                              LevelProgressService.IsUnlocked(_level.Index);

            _button.interactable = isUnlocked;

            if (_numberText != null)
            {
                _numberText.text = _level != null
                    ? _level.Index.ToString()
                    : string.Empty;

                _numberText.gameObject.SetActive(isUnlocked);
            }

            if (_lockIcon != null)
            {
                _lockIcon.SetActive(!isUnlocked);
            }
        }

        private bool EnsureButton()
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            if (_button != null)
            {
                return true;
            }

            Debug.LogError("LevelButtonView requires a Button component on the same GameObject.", this);
            return false;
        }

        private void OnClick()
        {
            if (_level == null ||
                !LevelProgressService.IsUnlocked(_level.Index))
            {
                return;
            }

            LevelProgressService.SetCurrentLevelIndex(_level.Index);
            LevelSceneLoader.Load(_level);
        }
    }
}