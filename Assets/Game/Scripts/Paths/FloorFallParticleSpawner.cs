using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(FloorFallController))]
public class FloorFallParticleSpawner : MonoBehaviour
{
    [Header("Источник события")]
    [SerializeField] private FloorFallController _fallController;

    [Header("Префаб частиц")]
    [Tooltip("Префаб ParticleSystem, который будет пулиться. " +
             "ВАЖНО: Play On Awake должен быть выключен, а Stop Action = Disable " +
             "или Callback, чтобы частицы корректно возвращались в пул.")]
    [SerializeField] private ParticleSystem _particlesPrefab;

    [Header("Пул")]
    [SerializeField, Min(1)] private int _defaultCapacity = 20;
    [SerializeField, Min(1)] private int _maxSize = 100;

    [Header("Количество за спавн")]
    [Tooltip("Сколько ParticleSystem-инстансов спавнить за одно событие")]
    [SerializeField, Min(1)] private int _particlesPerBurst = 3;

    [Tooltip("Случайное количество (от 1 до _particlesPerBurst). " +
             "Если выключено — всегда ровно _particlesPerBurst.")]
    [SerializeField] private bool _randomizeParticlesPerBurst = false;

    [Tooltip("Задержка между спавном каждого следующего инстанса (0 = все сразу)")]
    [SerializeField, Min(0f)] private float _delayBetweenSpawns = 0.05f;

    [Header("Позиционирование")]
    [Tooltip("Смещение точки спавна относительно сегмента (локально к сегменту)")]
    [SerializeField] private Vector3 _spawnOffset = Vector3.zero;
    [Tooltip("Разброс позиции спавна (в мировых единицах) вокруг сегмента")]
    [SerializeField] private Vector3 _spawnScatter = new Vector3(1f, 0.2f, 1f);
    [Tooltip("Случайный поворот частиц вокруг Y")]
    [SerializeField] private bool _randomYRotation = true;

    [Header("Страховка")]
    [Tooltip("Максимальное время жизни партикла, после которого он вернётся в пул " +
             "даже если события остановки не было (секунды)")]
    [SerializeField, Min(0.1f)] private float _maxLifetimeFallback = 5f;

    private ObjectPool<ParticleSystem> _pool;
    private readonly List<ParticleSystem> _activeParticles = new List<ParticleSystem>();

    private void Awake()
    {
        if (_fallController == null)
            _fallController = GetComponent<FloorFallController>();

        if (_particlesPrefab == null)
        {
            Debug.LogError($"{nameof(FloorFallParticleSpawner)}: не назначен префаб частиц.", this);
            enabled = false;
            return;
        }

        _pool = new ObjectPool<ParticleSystem>(
            createFunc: CreateParticle,
            actionOnGet: OnGetFromPool,
            actionOnRelease: OnReleaseToPool,
            actionOnDestroy: OnDestroyParticle,
            collectionCheck: false,
            defaultCapacity: _defaultCapacity,
            maxSize: _maxSize
        );
    }

    private void OnEnable()
    {
        if (_fallController != null)
            _fallController.SegmentLanded += OnSegmentLanded;
    }

    private void OnDisable()
    {
        if (_fallController != null)
            _fallController.SegmentLanded -= OnSegmentLanded;
    }

    private void OnDestroy()
    {
        foreach (ParticleSystem ps in _activeParticles)
        {
            if (ps != null)
                Destroy(ps.gameObject);
        }
        _activeParticles.Clear();
    }

    private void OnSegmentLanded(Vector3 worldPosition)
    {
        SpawnBurst(worldPosition);
    }

    /// <summary>
    /// Спавнит несколько ParticleSystem вокруг точки.
    /// </summary>
    public void SpawnBurst(Vector3 centerWorldPosition)
    {
        int count = _randomizeParticlesPerBurst
            ? Random.Range(1, _particlesPerBurst + 1)
            : _particlesPerBurst;

        if (_delayBetweenSpawns <= 0f)
        {
            // Все сразу — без корутины
            for (int i = 0; i < count; i++)
                SpawnSingle(centerWorldPosition);
        }
        else
        {
            StartCoroutine(SpawnWithDelay(centerWorldPosition, count));
        }
    }

    private IEnumerator SpawnWithDelay(Vector3 centerWorldPosition, int count)
    {
        for (int i = 0; i < count; i++)
        {
            SpawnSingle(centerWorldPosition);

            if (i < count - 1)
                yield return new WaitForSeconds(_delayBetweenSpawns);
        }
    }

    private void SpawnSingle(Vector3 centerWorldPosition)
    {
        ParticleSystem ps = _pool.Get();

        // Позиция с разбросом
        Vector3 scatter = new Vector3(
            Random.Range(-_spawnScatter.x, _spawnScatter.x),
            Random.Range(-_spawnScatter.y, _spawnScatter.y),
            Random.Range(-_spawnScatter.z, _spawnScatter.z)
        );

        ps.transform.position = centerWorldPosition + scatter + _spawnOffset;

        // Случайный поворот
        float yRot = _randomYRotation ? Random.Range(0f, 360f) : 0f;
        ps.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        // Случайный масштаб для разнообразия (0.8–1.2)
        float scale = Random.Range(0.8f, 1.2f);
        ps.transform.localScale = Vector3.one * scale;

        ps.Clear(true);
        ps.Play(true);

        _activeParticles.Add(ps);

        StartCoroutine(ReturnAfterLifetime(ps));
    }

    private IEnumerator ReturnAfterLifetime(ParticleSystem ps)
    {
        float lifetime = _maxLifetimeFallback;

        if (ps != null)
        {
            var main = ps.main;
            float duration = main.duration;
            float startLifetime = main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants
                ? main.startLifetime.constantMax
                : main.startLifetime.constant;
            lifetime = duration + startLifetime + 0.1f;
        }

        yield return new WaitForSeconds(lifetime);

        if (ps != null && _activeParticles.Contains(ps))
        {
            Release(ps);
        }
    }

    private void Release(ParticleSystem ps)
    {
        if (ps == null) return;

        _activeParticles.Remove(ps);

        if (ps.gameObject.activeSelf)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _pool.Release(ps);
        }
    }

    // ----- ObjectPool callbacks -----

    private ParticleSystem CreateParticle()
    {
        ParticleSystem instance = Instantiate(_particlesPrefab, transform);

        var main = instance.main;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;

        instance.gameObject.SetActive(false);
        return instance;
    }

    private void OnGetFromPool(ParticleSystem ps)
    {
        ps.gameObject.SetActive(true);
    }

    private void OnReleaseToPool(ParticleSystem ps)
    {
        ps.gameObject.SetActive(false);
        ps.transform.SetParent(transform, false);
        ps.transform.localScale = Vector3.one; // сбрасываем масштаб
    }

    private void OnDestroyParticle(ParticleSystem ps)
    {
        if (ps != null)
            Destroy(ps.gameObject);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.5f);

        FloorFallController controller = _fallController != null
            ? _fallController
            : GetComponent<FloorFallController>();

        if (controller == null) return;

        Segment[] segments = controller.GetComponentsInChildren<Segment>(true);
        foreach (Segment segment in segments)
        {
            if (segment == null) continue;

            Vector3 center = segment.transform.position + _spawnOffset;
            Gizmos.DrawWireCube(center, _spawnScatter * 2f);
        }
    }
#endif
}