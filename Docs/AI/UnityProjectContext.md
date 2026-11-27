# Unity project context

Refreshed on 2026-11-27 from baseline commit ed4f6fd1.

- Confirmed root: `/Users/admin/Downloads/Lumberjack`; Unity 2022.3.62f2; active build target WebGL.
- Built-in renderer (no SRP package); legacy Input Manager (`activeInputHandler: 0`). Player movement uses NavMeshAgent and KeyboardInput/Mover.
- First-party runtime code: Assets/Game/Scripts; authoring and validation: Assets/Editor; level data: Assets/Game/Levels; scenes: Assets/Game/Scenes.
- MonoBehaviour components with serialized references and C# events. LevelObjectivesTracker owns objective state; LevelObjectiveTarget reports arrival and advances marker chains on actual objective completion; TutorialController owns arrow steps.
- Build scenes: MainMenu, then Level01 through Level15. LevelCatalog and LevelFlowController connect the level picker, restart, and next-level buttons. SaveManager persists completed levels and the current level in save.json under Application.persistentDataPath.
- Relevant dependencies: AI Navigation 1.1.7, TMP 3.0.7, uGUI 1.0.0, UniTask, DOTween, and PluginYG2. The YandexGames WebGL template forwards platform pause and resume to PluginYG2. In-game language selection uses Russian, English, and Turkish.
- Unity MCP is connected and supports live component inspection, in-memory C# execution, compilation and Play Mode checks. Existing Editor validation scripts exist; no first-party dedicated test assembly found in the inspected directories.
- The resource HUD uses CanvasWalletIcon and CanvasLootIcons, nested in UI Menu or instantiated per scene. PlayerWallet supplies the coin total. ResourceCounterUI listens to BackpackStacks and hides zero-quantity resources.
- HelperShop decides hiring eligibility using trader availability. HelperShopCard owns the visible card state, while LanguageYG writes the lock text. Some levels have scene-local copies of the helper and upgrade rows. Edits to shared prefabs need a check of Level07–Level15.
- WinWindowController is created in MainMenu and persists across levels. It opens on level completion and has an existing Space shortcut in Editor and WebGL. It owns a modal pause. Platform focus and ads enter through PluginYG2, with time scale and input restored when the last pause ends.
- The ChatGPT project mirror is a reference workspace. This Unity project lives on the laptop at the verified path above. The 2026-11-27 review handoff is below.

The review used Packages/manifest.json, ProjectSettings/ProjectSettings.asset, EditorBuildSettings.asset, MainMenu.unity, Level01–Level15, the shared UI prefabs, UI and Levels scripts, and the YandexGames WebGL template.


## Замечания к WebGL от 27 ноября 2026

- HUD. Монеты и ресурсы используют компактные планки из тёмного дерева. Иконка стоит слева, число справа. Оба элемента отступают от края. У длинных чисел размер уменьшается. На уровнях 09–14 сумма связана с кошельком игрока, на уровне 15 сохранены свои иконки ресурсов.
- Локализация. Логотипы главного меню переключаются между «Лесоруб», Lumberjack и Oduncu. Условия найма используют название соответствующей лавки. У карточек улучшений заголовок, уровень, эффект и цена размещены раздельно. Журнал заданий обновляет подписи при смене языка.
- Победа. Окно удерживает свою паузу, пока открыто. Яндекс SDK отдельно управляет паузой при смене вкладки. После возврата доступны кнопки окна, а мир продолжает ждать закрытия окна или перехода на другой уровень.
- Проверка Unity. В MainMenu и 15 игровых сценах проверены 259 подписей с русскими, английскими и турецкими вариантами. Измерены 777 вариантов текста, включая 59 условий найма и 99 подписей в строках улучшений. Во всех игровых сценах счётчики монет связаны с кошельком. В Play Mode проверены оба порядка событий возврата на вкладку, пауза при открытии поверх платформенной паузы и кнопка «Заново».
- Сценарий на ноутбуке. Открыть уровень 8 из главного меню, проверить ходьбу, нажать пробел, перейти на другую вкладку и вернуться. До закрытия окна победы WASD и стрелки не должны двигать персонажа. Нажатие «Заново» должно перезагрузить уровень и восстановить управление.
- Дополнительная проверка. В журнале заданий измерены 294 переведённые подписи. На уровне 08 одинаковые суммы монет и древесины отображались одним шрифтом размером 34,1. При обнулении древесины счётчик скрылся.
- Архив на ноутбуке. `/Users/admin/Downloads/Lumberjack-WebGL-HUD-20261127.zip`. Unity собрала 16 сцен с нулём ошибок. Пакет содержит 97 538 640 байта после распаковки ZIP. В корне есть `index.html`, а имена файлов внутри используют латиницу. [Требования Яндекс Игр](https://yandex.ru/dev/games/doc/ru/console/add-new-game)
- Сценарий паузы выполнен на файлах из финального ZIP в Chromium с локальной имитацией Яндекс SDK. После смены вкладки движение оставалось заблокировано до «Заново». В том же браузере просмотрены меню и магазины на трёх языках, проверена портретная раскладка, русский логотип также проверен с эмуляцией iPhone 13. В headless Chromium воспроизводятся прежние ошибки декодирования звука. В Unity остались четыре предупреждения о шейдерах двух объектов Terrain.
- Повторная проверка HUD. Во всех 15 игровых сценах проверены 15 счётчиков монет и 50 ресурсных счётчиков. На уровне 08 в Play Mode на одном кадре показаны 28 монет, 12 древесины и 7 камня. Дополнительно проверено отображение всех 10 цифр числа 2 147 483 647 внутри подложки.
