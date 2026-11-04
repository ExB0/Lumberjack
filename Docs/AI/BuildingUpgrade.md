# Building upgrade (home improvement) — 2026-11-04

Задача: дом, построенный зоной, можно улучшать. Над домом появляется значок, когда хватает ресурсов; клик/тап по дому открывает панель, в ней кнопка «Улучшить». Улучшение меняет визуал дома (префаб стадии) и списывает ресурсы из рюкзака.

Сохранения не трогались: уровень живёт в рамках сессии, `GameSaveData`/`SaveManager` не менялись.

## Код

Папка: `Assets/Game/Scripts/Buildings/` (namespace `Buildings`).

- `BuildingUpgradeStage.cs` — запись таблицы улучшений: `LootType`, количество, префаб здания после улучшения.
- `UpgradableBuilding.cs` — вешается на отдельный объект-организатор (не на сам дом, потому что дом подменяется): список стадий, текущий уровень, `CanUpgrade`, `TryUpgrade()`, события `Changed` и `Upgraded`. Умеет принять построенный дом у `UnloadZone` (событие `Built`) либо взять готовый дом из `_visualRoot`.
- `LootSpend.cs` — атомарное списание ресурсов из `BackpackStacks`: `CanAfford` проверяет реально доступное количество, `TrySpend` списывает всё или ничего.
- `LootNames.cs` — русские названия `LootType` для панели.
- `BuildingUpgradeHint.cs` — значок над домом: билборд к камере, покачивание, виден только когда `CanUpgrade`.
- `BuildingUpgradeSelector.cs` — тап/клик по дому (мышь и палец), игнорирует UI и перетаскивания, находит дом по коллайдеру через `UpgradableBuilding.Owns`.
- `BuildingUpgradeBoard.cs` — панель: уровень, цена следующего уровня, кнопка «Улучшить», закрытие. Все ссылки на UI необязательны.

Правка вне папки: в `Assets/Game/Scripts/Player/ResourceStack.cs` добавлено свойство `AvailableAmount` (сколько из стека можно потратить прямо сейчас, без предметов, которые уже забрал сборщик). Существующее поведение не менялось.

## Как подключить в сцене

1. Под `LevelSystems/Buildings` создать пустой объект `House Upgrade`, на него — `UpgradableBuilding`.
   - `Backpack` → компонент `BackpackStacks` у Player.
   - `Build Zone` → `House Unload Zone`.
   - `Visual Root` → новый пустой дочерний объект (например `Visual`), в нём будет жить дом.
2. В `Stages` добавить элементы: `Loot Type` (например Wood), `Amount`, `Prefab` — префаб дома этой стадии. Элемент 0 = улучшение с 1-го уровня на 2-й.
3. Значок: дочерний объект со спрайтом иконки + `BuildingUpgradeHint` (`Building` → House Upgrade, `Icon` → сам объект значка).
4. Панель: `BuildingUpgradeBoard` на корне панели, проставить `Root`, тексты и кнопки. Отдельный объект сцены с `BuildingUpgradeSelector`, в нём `Board` → эта панель.

Логика: пока дом не построен, улучшение недоступно; после постройки дом переезжает в `Visual Root` и становится первым уровнем.

## Проверка

- Компиляция: весь набор исходников `Assembly-CSharp` (374 файла csproj) + 7 новых файлов прогнан внешним Roslyn из установленного Unity 2022.3.62f2. В файлах `Buildings/*` ошибок и предупреждений нет. Остались 3 сообщения `CS0576` в `Assets/Plugins/Demigiant/DOTween/Modules/DOTweenModuleUI.cs` (конфликт псевдонима `Outline` с `QuickOutline`) — это не наши файлы и внешняя сборка без Unity-контекста; в редакторе проект собирается как раньше.
- Полная проверка в редакторе не выполнена: Unity на проекте была запущена, batchmode-сборка не стартовала (`another Unity instance is running with this project open`).
- В Play Mode не проверялось: появления значка, клика по дому, списания ресурсов, подмены префаба и порядка событий.

## Что осталось решить

- Список стадий (какие префабы домов и по сколько ресурсов) — заполняется в инспекторе.
- Панель «Home Improvement Board» в проекте отсутствует; нужно собрать её в сцене и проставить ссылки.
- Иконка значка: взять `Assets/Hyper_Casual_UI/Sprites/Icons/upgrade.png` или свою.

## Тестовая сборка в Level01 (2026-11-04)

`Assets/Editor/BuildingUpgradeTestSetup.cs`, меню `Tools/Lumberjack/Building Upgrade`:

- `1. Setup Test On Tent` — работает на открытой сцене. Находит `SM_Bld_Tent_Single_01` (включая выключенные объекты), создаёт под `LevelSystems/Buildings` объект `House Upgrade (Test)` с дочерним `Visual`, переносит тент в `Visual` (это 1-й уровень), добавляет и связывает `UpgradableBuilding`, значок `BuildingUpgradeHint` (спрайт `upgrade.png`), панель `Home Improvement Board (Test)` на отдельном Canvas и объект с `BuildingUpgradeSelector`.
- `2. Remove Test Setup` — удаляет созданное и возвращает тент обратно в `LevelSystems/Buildings`.
- Стадии теста: `SM_Bld_Preset_Shelter_01_Optimized` (2 дерева), `SM_Bld_Preset_Hut_01_Optimized` (4), `SM_Bld_Preset_House_01_A_Optimized` (6). Все — из `PolygonFantasyKingdom/Prefabs/Buildings/Preset_Houses`.
- Шрифт панели — `Roboto-Bold SDF` (тот же, что в игровом UI, с кириллицей).
- Если у префаба дома нет коллайдеров, ставится `BoxCollider` по границам рендереров: в редакторе для тента и в рантайме для каждой новой стадии (`UpgradableBuilding.EnsureClickCollider`).
- Проверка: редакторный скрипт прогнан тем же внешним компилятором, ошибок нет. В Unity меню ещё не запускалось, Play Mode не проверялся.

## Правка значка (2026-11-04)

По просьбе: позиция значка задаётся в сцене вручную и кодом не меняется. Из `BuildingUpgradeHint` убраны подтягивание к дому (`HintPosition`, `_hintAnchor`, `_hintHeight`, `_followSpeed`, `_heightOffset`) и покачивание (`_bobHeight`, `_bobSpeed`). Осталось: показ/скрытие по доступности улучшения и поворот к камере (`_billboard`, можно выключить). Стартовая позиция объекта в сцене сохраняется как выставлена.

Заодно из `UpgradableBuilding` удалены ставшие ненужными `HintPosition` и `GetVisualCenter`; в редакторном скрипте больше нет записи `_hintHeight`.
