using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(FloorFallController))]
public class FloorFallParticleSpawner : MonoBehaviour
{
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

    private readonly List<ParticleSystem> _activeParticles = new();

    private ObjectPool<ParticleSystem> _pool;
    private FloorFallController _fallController;

    private void Awake()
    {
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

    public void SpawnBurst(Vector3 centerWorldPosition)
    {
        int count = _randomizeParticlesPerBurst
            ? Random.Range(1, _particlesPerBurst + 1)
            : _particlesPerBurst;

        if (_delayBetweenSpawns <= 0f)
        {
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

        Vector3 scatter = new(
            Random.Range(-_spawnScatter.x, _spawnScatter.x),
            Random.Range(-_spawnScatter.y, _spawnScatter.y),
            Random.Range(-_spawnScatter.z, _spawnScatter.z));

        ps.transform.position = centerWorldPosition + GetRandomScatter() + _spawnOffset;

        float yRot = _randomYRotation ? Random.Range(0f, 360f) : 0f;
        ps.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        float scale = Random.Range(0.8f, 1.2f);
        ps.transform.localScale = Vector3.one * scale;

        ps.Clear(true);
        ps.Play(true);

        _activeParticles.Add(ps);

        StartCoroutine(ReturnAfterLifetime(ps));
    }

    private Vector3 GetRandomScatter()
    {
        //return new(
        //    Random.Range(-_spawnScatter.x, _spawnScatter.x),
        //    Random.Range(-_spawnScatter.y, _spawnScatter.y),
        //    Random.Range(-_spawnScatter.z, _spawnScatter.z));

        return new(
           GetScatterAxis(_spawnScatter.x),
           GetScatterAxis(_spawnScatter.y),
           GetScatterAxis(_spawnScatter.z));
    }

    private float GetScatterAxis(float spawnScatter)
    {
        return Random.Range(-spawnScatter, spawnScatter);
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
        ps.transform.localScale = Vector3.one;
    }

    private void OnDestroyParticle(ParticleSystem ps)
    {
        if (ps != null)
            Destroy(ps.gameObject);
    }
}