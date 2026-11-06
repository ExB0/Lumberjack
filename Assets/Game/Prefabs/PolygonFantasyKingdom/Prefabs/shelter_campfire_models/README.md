# Шалаш и костёр — модели для Unity

Сделаны две отдельные модели в стиле low-poly / Polygon Fantasy:
- **SM_Prop_Shelter_01** — шалаш-навес A-frame, по силуэту близкий к `SM_Bld_Tent_Single_01`, но из жердей и соломы.
- **SM_Prop_Campfire_01** — костёр с каменным кольцом, брёвнами, углями и пламенем.

## Файлы

| Модель | FBX | Blender |
|---|---|---|
| Шалаш | `fbx/SM_Prop_Shelter_01.fbx` | `SM_Prop_Shelter_01.blend` |
| Костёр | `fbx/SM_Prop_Campfire_01.fbx` | `SM_Prop_Campfire_01.blend` |

Превью: `preview/shelter_3q.png`, `preview/shelter_front.png`, `preview/campfire_3q.png`, `preview/campfire_front.png`, общий вид — `preview/context_shelter_campfire.png`.

## Габариты и полигонаж

### SM_Prop_Shelter_01
- Габариты с колышками и верёвками: **3.98 × 3.86 × 2.26 м**.
- Сам шалаш (крыша/каркас): около **2.9 × 3.45 × 2.08 м**.
- Треугольники: **9 092**; вершины: **5 472**.
- Origin — в центре на земле (0, 0, 0). Вход смотрит в **−Y** (в Blender).

Состав:
- `Shelter_Frame` — A-образные опоры, коньковый прогон, перекладины, боковые балки.
- `Shelter_Roof` — два ската, соломенные пучки, конёк, свесы, отдельная тёмная подложка.
- `Shelter_BackWall` — задняя стенка: шкура + плетёные жерди.
- `Shelter_Interior` — соломенная лежанка, подушка, пень-табурет, поленница.
- `Shelter_Details` — верёвки, колышки, обвязки.

### SM_Prop_Campfire_01
- Габариты: **1.67 × 1.67 × 1.0 м**; каменное кольцо — около **1.3 м** в диаметре.
- Треугольники: **2 194**; вершины: **1 257**.
- Origin — в центре на земле.

Состав:
- `Campfire_Stones` — 11 камней по кругу + 3 внутренних.
- `Campfire_Ash` — зола и небольшие насыпи.
- `Campfire_Logs` — 5 брёвен «шалашиком» + 2 бревна сбоку.
- `Campfire_Embers` — угли с эмиссией.
- `Campfire_Flames` — 6 мешей пламени (внешние языки, средние, ядро).

## Материалы

Текстуры не используются — только материалы с base color / roughness и эмиссией. Это удобно для быстрого импорта и стилизации; при необходимости можно заменить на общий атлас проекта.

Эмиссионные материалы:
- `Flame_Outer`, `Flame_Mid`, `Flame_Core` — пламя;
- `Ember`, `Ember_Hot` — угли.

В Unity:
- включить **Emission** у этих материалов (URP/HDRP — Emissive Color + Intensity);
- пламя — отдельные меши, их можно анимировать масштабом/вращением или заменить на VFX;
- для огня можно добавить Point Light в сцене (в FBX свет не экспортировался).

## Импорт

- FBX 7400, Y-up, масштаб 1 unit = 1 m.
- Материалы идут отдельными слотами; текстуры не встроены.
- Модели раздельные: шалаш и костёр не объединены в один FBX.
- Рекомендуется импорт с `Material Creation Mode = Standard` / `Import Materials`, затем при необходимости заменить материалы на проектные.

## Превью

- Шалаш: `preview/shelter_3q.png`, `preview/shelter_front.png`, `preview/shelter_side.png`, `preview/shelter_back.png`.
- Костёр: `preview/campfire_3q.png`, `preview/campfire_front.png`, `preview/campfire_side.png`, `preview/campfire_back.png`.
- Вместе: `preview/context_shelter_campfire.png`.

Исходные скрипты генерации: `../scripts/build_shelter.py`, `../scripts/build_campfire.py`, `../scripts/preview_models.py`.
