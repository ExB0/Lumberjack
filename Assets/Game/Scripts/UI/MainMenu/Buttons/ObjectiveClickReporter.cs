using Levels;
using UnityEngine;
using UnityEngine.UI;

namespace UI.MainMenu.Buttons
{
    [RequireComponent(typeof(Button))]
    public class ObjectiveClickReporter : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesTracker _objectivesTracker;
        [SerializeField] private string _objectiveId = "improve_house";

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnButtonClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnButtonClicked);
        }

        private void OnButtonClicked()
        {
            if (_objectivesTracker == null)
            {
                Debug.LogWarning($"[{name}] LevelObjectivesTracker не найден на сцене!");
                return;
            }

            if (string.IsNullOrEmpty(_objectiveId))
            {
                Debug.LogWarning($"[{name}] Не указан ID задания!");
                return;
            }

            _objectivesTracker.ReportBuilt(_objectiveId);
        }
    }
}
