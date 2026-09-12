using SaveSystem;
using UnityEngine;

namespace Buildings
{
    // Компонент на объекте-стройплощадке в сцене.
    // _buildingId должен быть уникальным на уровне ВСЕЙ игры (не только сцены),
    // поэтому проще всего задавать его как "ИмяСцены_НомерЗдания".
    public class Building : MonoBehaviour
    {
        [SerializeField] private string _buildingId;
        [SerializeField] private BuildingDefinition _definition;

        [Header("Визуал")]
        [SerializeField] private GameObject _unbuiltVisual;
        [SerializeField] private GameObject _builtVisual;

        private int _contributedAmount;
        private bool _isBuilt;

        public bool IsBuilt => _isBuilt;
        public BuildingDefinition Definition => _definition;

        private void Start()
        {
            if (string.IsNullOrEmpty(_buildingId))
                Debug.LogError($"{name}: не задан _buildingId — сохранение не будет работать");

            // Если здание уже было построено раньше — сразу показываем готовый вид,
            // без прохождения анимации стройки заново
            if (SaveManager.Instance != null && BuildingSaveService.IsBuilt(_buildingId))
            {
                ApplyBuiltState(instant: true);
            }
            else
            {
                SetVisual(built: false);
            }
        }

        // Вызывай это из логики сдачи ресурсов (например, из UnloadZone или отдельной зоны стройки)
        public void Contribute(int amount)
        {
            if (_isBuilt) return;

            _contributedAmount += amount;

            if (_contributedAmount >= _definition.RequiredAmount)
                Complete();
        }

        private void Complete()
        {
            if (_isBuilt) return;

            ApplyBuiltState(instant: false);
            BuildingSaveService.MarkBuilt(_buildingId);
        }

        private void ApplyBuiltState(bool instant)
        {
            _isBuilt = true;
            SetVisual(built: true);

            // Место под анимацию/VFX постройки, если instant == false —
            // сейчас переключаем мгновенно, при желании добавь сюда партиклы/твин
        }

        private void SetVisual(bool built)
        {
            if (_unbuiltVisual != null) _unbuiltVisual.SetActive(!built);
            if (_builtVisual != null) _builtVisual.SetActive(built);
        }
    }
}
