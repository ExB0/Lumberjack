using Levels;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class LevelButtonView : MonoBehaviour
    {
        [SerializeField] private LevelDefinition _level;
        [SerializeField] private Button _button;
        [SerializeField] private Image _preview;
        [SerializeField] private GameObject _lockIcon;
        [SerializeField] private GameObject _completedIcon;

        private void OnEnable()
        {
            Refresh();
        }
        
        public void Refresh()
        {
            if (_preview != null)
                _preview.sprite = _level.Preview;

            bool isCompleted = LevelProgressService.IsCompleted(_level.Index);
            bool isUnlocked = isCompleted || LevelProgressService.IsUnlocked(_level.Index);
            bool isLocked = !isUnlocked;

            _lockIcon.SetActive(isLocked);
            _completedIcon.SetActive(isCompleted);
            _button.interactable = !isLocked;

            _button.onClick.RemoveAllListeners();
            if (!isLocked)
                _button.onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            LevelProgressService.SetCurrentLevelIndex(_level.Index);
            LevelSceneLoader.Load(_level);
        }
    }
}