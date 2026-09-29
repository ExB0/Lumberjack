using UnityEngine;

public class SparkleSpawner : MonoBehaviour
{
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

    void Start()
    {
        ScheduleNext();
    }

    void Update()
    {
        _nextSpawn -= Time.deltaTime;
        if (_nextSpawn <= 0f)
        {
            Spawn();
            ScheduleNext();
        }
    }

    void ScheduleNext()
    {
        _nextSpawn = Random.Range(spawnInterval.x, spawnInterval.y);
    }

    void Spawn()
    {
        // Случайная позиция внутри прямоугольника
        Vector2 offset = new Vector2(
            Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f),
            Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f)
        );

        Vector3 pos = transform.position + (Vector3)offset;
        GameObject go = Instantiate(sparklePrefab, pos, Quaternion.identity);

        // Случайный поворот — блик смотрит в разные стороны
        go.transform.SetParent(transform);
        go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

        // Случайный размер
        float size = Random.Range(sizeRange.x, sizeRange.y);
        go.transform.localScale = Vector3.one * size;

        // Случайная длительность
        float life = Random.Range(lifetimeRange.x, lifetimeRange.y);

        // Запуск анимации появления/исчезновения
        var anim = go.AddComponent<SparkleAnimator>();
        anim.Play(life);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, areaSize.y, 0.1f));
    }
}