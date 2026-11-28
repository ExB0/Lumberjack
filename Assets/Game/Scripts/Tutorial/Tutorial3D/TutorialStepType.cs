using UnityEngine;

namespace Tutorial.Tutorial3D
{
    public enum TutorialStepType
    {
        [InspectorName("Выберите тип шага")] NotConfigured = 0,
        [InspectorName("Подойти к точке")] ReachTarget = 1,
        [InspectorName("Собрать ресурс")] CollectResource = 2,
        [InspectorName("Набрать ресурс в рюкзак")] HaveResource = 3,
        [InspectorName("Построить здание")] BuildStructure = 4,
        [InspectorName("Продать ресурс")] SellResource = 5,
        [InspectorName("Нажать кнопку")] ClickButton = 6,
        [InspectorName("Выполнить цель уровня")] CompleteObjective = 7,
        [InspectorName("Уничтожить объект ресурса")] DestroyResource = 8,
        [InspectorName("Улучшить здание")] ImproveBuilding = 9,
        [InspectorName("Разжечь костер")] LightBonfire = 10,
        [InspectorName("Цель при нужном балансе")] ObjectiveWithBalance = 11
    }
}
