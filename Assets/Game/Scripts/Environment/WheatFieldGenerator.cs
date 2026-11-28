using UnityEngine;

namespace Environment
{
    using UnityEngine.AI; // Обязательно добавляем это пространство имен

    public class WheatFieldGenerator : MonoBehaviour
    {
        private const int MinimumPolygonPoints = 3;
        private const float GroundRayOriginY = 50f;
        private const int MinimumGizmoPoints = 2;
        private const float PerimeterGizmoRadius = 0.3f;

        [Header("Настройки поля")]
        [Tooltip("Точки периметра. Важно: они должны идти по порядку (по кругу)!")]
        [SerializeField] private Transform[] _perimeterPoints;

        [Tooltip("Префаб пшеницы")]
        [SerializeField] private GameObject _wheatPrefab;

        [Tooltip("Расстояние между кустами пшеницы")]
        [SerializeField] private float _spacing = 1.5f;

        [Tooltip("Случайное смещение, чтобы поле не выглядело как сетка")]
        [SerializeField] private float _randomOffset = 0.5f;

        [Header("Настройки NavMesh")]
        [Tooltip("Максимальная дистанция поиска NavMesh вниз/вверх от точки")]
        [SerializeField] private float _maxNavMeshDistance = 50f;

        [Tooltip("Маска областей NavMesh (оставьте AllAreas, если не уверены)")]
        [SerializeField] private int _navMeshAreaMask = NavMesh.AllAreas;

        [Header("Опции")]
        [Tooltip("Спавнить при запуске игры?")]
        [SerializeField] private bool _generateOnStart = true;

        private void Start()
        {
            if (_generateOnStart)
            {
                GenerateField();
            }
        }

        [ContextMenu("Сгенерировать поле")]
        public void GenerateField()
        {
            if (_perimeterPoints == null || _perimeterPoints.Length < MinimumPolygonPoints)
            {
                Debug.LogError("Для генерации нужно минимум 3 точки периметра!");
                return;
            }

            if (_wheatPrefab == null)
            {
                Debug.LogError("Не назначен префаб пшеницы!");
                return;
            }

            // 1. Находим крайние границы (Bounding Box)
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            foreach (var point in _perimeterPoints)
            {
                if (point.position.x < minX)
                {
                    minX = point.position.x;
                }

                if (point.position.x > maxX)
                {
                    maxX = point.position.x;
                }

                if (point.position.z < minZ)
                {
                    minZ = point.position.z;
                }

                if (point.position.z > maxZ)
                {
                    maxZ = point.position.z;
                }
            }

            // Конвертируем точки в Vector3 для математики
            Vector3[] polygonVertices = new Vector3[_perimeterPoints.Length];
            for (int i = 0; i < _perimeterPoints.Length; i++)
            {
                polygonVertices[i] = _perimeterPoints[i].position;
            }

            int spawnedCount = 0;

            // 2. Проходимся сеткой по Bounding Box
            for (float x = minX; x <= maxX; x += _spacing)
            {
                for (float z = minZ; z <= maxZ; z += _spacing)
                {
                    // Добавляем случайное смещение
                    float offsetX = Random.Range(-_randomOffset, _randomOffset);
                    float offsetZ = Random.Range(-_randomOffset, _randomOffset);

                    // Y-координата не важна для проверки полигона, ставим любую
                    Vector3 checkPoint = new Vector3(x + offsetX, 0, z + offsetZ);

                    // 3. Проверяем, находится ли точка внутри многоугольника
                    if (IsPointInPolygon(checkPoint, polygonVertices))
                    {
                        // 4. Ищем ближайшую точку на NavMesh
                        // Берем точку повыше (Y = 50), чтобы точно захватить рельеф
                        Vector3 rayStart = new Vector3(checkPoint.x, GroundRayOriginY, checkPoint.z);

                        if (NavMesh.SamplePosition(rayStart, out NavMeshHit hit, _maxNavMeshDistance, _navMeshAreaMask))
                        {
                            // Спавним пшеницу на поверхности NavMesh
                            Quaternion randomRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                            GameObject wheat = Instantiate(_wheatPrefab, hit.position, randomRotation);

                            // Делаем пшеницу дочерней объекта
                            wheat.transform.SetParent(transform);

                            spawnedCount++;
                        }
                    }
                }
            }

            Debug.Log($"Генерация завершена! Создано кустов пшеницы: {spawnedCount}");
        }

        // Математический алгоритм: проверяет, лежит ли точка внутри полигона
        private bool IsPointInPolygon(Vector3 point, Vector3[] polygon)
        {
            bool inside = false;
            int j = polygon.Length - 1;

            for (int i = 0; i < polygon.Length; i++)
            {
                if (((polygon[i].z > point.z) != (polygon[j].z > point.z)) &&
                    (point.x < (polygon[j].x - polygon[i].x) * (point.z - polygon[i].z) / (polygon[j].z - polygon[i].z) + polygon[i].x))
                {
                    inside = !inside;
                }
                j = i;
            }

            return inside;
        }

        // Рисуем линии периметра в редакторе
        private void OnDrawGizmos()
        {
            if (_perimeterPoints == null || _perimeterPoints.Length < MinimumGizmoPoints)
            {
                return;
            }

            Gizmos.color = Color.yellow;

            for (int i = 0; i < _perimeterPoints.Length; i++)
            {
                if (_perimeterPoints[i] == null)
                {
                    continue;
                }

                int nextIndex = (i + 1) % _perimeterPoints.Length;
                if (_perimeterPoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(_perimeterPoints[i].position, _perimeterPoints[nextIndex].position);
                    Gizmos.DrawWireSphere(_perimeterPoints[i].position, PerimeterGizmoRadius);
                }
            }
        }
    }
}
