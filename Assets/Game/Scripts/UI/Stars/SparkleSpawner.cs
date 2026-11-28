using UnityEngine;

namespace UI.Stars
{
    public class SparkleSpawner : MonoBehaviour
    {
        private const float GizmoDepth = 0.1f;

        [Header("Prefab с шейдером Sparkle")]
        public GameObject sparklePrefab;

        [Header("Интервал спавна (сек)")]
        public Vector2 spawnInterval = new Vector2(0.3f, 1.2f);

        [Header("Размер")]
        public Vector2 sizeRange = new Vector2(0.3f, 1.5f);

        [Header("Длительность жизни")]
        public Vector2 lifetimeRange = new Vector2(0.6f, 1.5f);

        [Header("Область спавна (локальные координаты)")]
        public Vector2 areaSize = new Vector2(10f, 6f);

        private float _nextSpawn;

        private void Start()
        {
            ScheduleNext();
        }

        private void Update()
        {
            _nextSpawn -= Time.deltaTime;
            if (_nextSpawn <= 0f)
            {
                Spawn();
                ScheduleNext();
            }
        }

        private void ScheduleNext()
        {
            _nextSpawn = Random.Range(spawnInterval.x, spawnInterval.y);
        }

        private void Spawn()
        {
            Vector2 offset = new Vector2(
                Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f),
                Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f)
            );

            Vector3 pos = transform.position + (Vector3)offset;
            GameObject go = Instantiate(sparklePrefab, pos, Quaternion.identity);

            go.transform.SetParent(transform);
            go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

            float size = Random.Range(sizeRange.x, sizeRange.y);
            go.transform.localScale = Vector3.one * size;

            float life = Random.Range(lifetimeRange.x, lifetimeRange.y);

            var anim = go.AddComponent<SparkleAnimator>();
            anim.Play(life);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, areaSize.y, GizmoDepth));
        }
    }
}