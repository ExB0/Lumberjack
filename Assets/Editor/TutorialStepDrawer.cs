using Tutorial.Tutorial3D;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(TutorialStep))]
public sealed class TutorialStepDrawer : PropertyDrawer
{
    private const float HelpHeight = 54f;
    private static readonly string[] Empty = { };
    private static readonly string[] Reach = { "_target", "_completionDistance" };
    private static readonly string[] Collect = { "_target", "_collectionLootType", "_requiredCollectionAmount" };
    private static readonly string[] Inventory = { "_target", "_inventoryLootType", "_requiredInventoryAmount" };
    private static readonly string[] Build = { "_target" };
    private static readonly string[] Sell = { "_target", "_saleLootType", "_requiredSaleAmount" };
    private static readonly string[] Click = { "_button" };
    private static readonly string[] Objective = { "_target", "_objectiveId" };
    private static readonly string[] BalanceObjective = { "_target", "_objectiveId", "_wallet", "_requiredMoney" };
    private static readonly string[] Improve = { "_target", "_objectiveId" };
    private static readonly string[] LightBonfire = { "_target", "_objectiveId" };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        if (!property.isExpanded) return line;
        var type = (TutorialStepType)property.FindPropertyRelative("_type").intValue;
        return line * (2 + Fields(type).Length) + HelpHeight + EditorGUIUtility.standardVerticalSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        int indent = EditorGUI.indentLevel;
        try
        {
            var typeProperty = property.FindPropertyRelative("_type");
            var type = (TutorialStepType)typeProperty.intValue;
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            string title = label.text + " — " + typeProperty.enumDisplayNames[typeProperty.enumValueIndex];
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, title, true);
            if (!property.isExpanded) return;

            EditorGUI.indentLevel++;
            Next(ref row);
            EditorGUI.PropertyField(row, typeProperty, new GUIContent("Тип шага"));
            type = (TutorialStepType)typeProperty.intValue;
            foreach (string name in Fields(type))
            {
                Next(ref row);
                EditorGUI.PropertyField(row, property.FindPropertyRelative(name), new GUIContent(Label(type, name)));
            }

            Next(ref row);
            row.height = HelpHeight;
            EditorGUI.HelpBox(EditorGUI.IndentedRect(row), Description(type),
                type == TutorialStepType.NotConfigured ? MessageType.Warning : MessageType.Info);
        }
        finally
        {
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }

    private static void Next(ref Rect row)
    {
        row.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
    }

    private static string[] Fields(TutorialStepType type)
    {
        switch (type)
        {
            case TutorialStepType.ReachTarget: return Reach;
            case TutorialStepType.CollectResource: return Collect;
            case TutorialStepType.HaveResource: return Inventory;
            case TutorialStepType.BuildStructure:
            case TutorialStepType.DestroyResource: return Build;
            case TutorialStepType.SellResource: return Sell;
            case TutorialStepType.ClickButton: return Click;
            case TutorialStepType.CompleteObjective: return Objective;
            case TutorialStepType.ObjectiveWithBalance: return BalanceObjective;
            case TutorialStepType.ImproveBuilding: return Improve;
            case TutorialStepType.LightBonfire: return LightBonfire;
            default: return Empty;
        }
    }

    private static string Label(TutorialStepType type, string field)
    {
        switch (field)
        {
            case "_target":
                switch (type)
                {
                    case TutorialStepType.BuildStructure: return "Зона постройки (Transform)";
                    case TutorialStepType.SellResource: return "Торговец / зона (Transform)";
                    case TutorialStepType.CollectResource:
                    case TutorialStepType.HaveResource: return "Начальная точка (необяз.)";
                    case TutorialStepType.CompleteObjective: return "Точка для стрелки (необяз.)";
                    case TutorialStepType.ImproveBuilding: return "Здание (Transform)";
                    case TutorialStepType.LightBonfire: return "Костёр (Transform)";
                    default: return "Цель (Transform)";
                }
            case "_completionDistance": return "Дистанция завершения";
            case "_button": return "Кнопка";
            case "_objectiveId": return "ID цели уровня";
            case "_wallet": return "Кошелёк игрока";
            case "_requiredMoney": return "Минимальный баланс";
            case "_saleLootType":
            case "_inventoryLootType":
            case "_collectionLootType": return "Ресурс";
            default: return "Количество";
        }
    }

    private static string Description(TutorialStepType type)
    {
        switch (type)
        {
            case TutorialStepType.ReachTarget: return "Завершается, когда игрок подходит к указанной точке.";
            case TutorialStepType.CollectResource: return "Считает новые ресурсы, собранные после начала этого шага.";
            case TutorialStepType.HaveResource: return "Ждёт указанное количество в рюкзаке. Уже имеющиеся ресурсы учитываются.";
            case TutorialStepType.BuildStructure: return "Укажите Transform зоны с UnloadZone. Завершение — после появления здания.";
            case TutorialStepType.SellResource: return "Укажите Transform торговца или зоны его постройки. Считает продажу этому торговцу после начала шага.";
            case TutorialStepType.ClickButton: return "Стрелка указывает на кнопку. Шаг завершается после её нажатия.";
            case TutorialStepType.ObjectiveWithBalance: return "Стрелка видна, пока в кошельке достаточно денег. После траты скрывается. Шаг завершается по указанной цели уровня.";
            case TutorialStepType.CompleteObjective: return "Использует общий прогресс цели из Level Definition, включая действия до начала шага.";
            case TutorialStepType.DestroyResource: return "Укажите Transform объекта с компонентом Resource. Завершение — после его уничтожения.";
            case TutorialStepType.ImproveBuilding: return "Укажите Transform здания (UpgradableBuilding) и ID цели. Завершение — после улучшения.";
            case TutorialStepType.LightBonfire: return "Укажите Transform костра. Шаг завершается после его разжигания.";
            default: return "Выберите тип шага. Появятся только относящиеся к нему настройки.";
        }
    }
}