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
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _numberText;
        [SerializeField] private GameObject _lockIcon;

        private void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            _button.onClick.AddListener(OnClick);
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
                _button.onClick.RemoveListener(OnClick);
        }

        public void Refresh()
        {
            if (_button == null)
                _button = GetComponent<Button>();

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
                _lockIcon.SetActive(!isUnlocked);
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