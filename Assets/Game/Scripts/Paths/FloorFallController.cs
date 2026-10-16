using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FloorFallController : MonoBehaviour
{
    [Header("Настройки анимации")]
    [SerializeField] private float fallDelay = 0.1f;        // Задержка между падением сегментов
    [SerializeField] private float liftHeight = 2f;          // На сколько поднять сегменты по Y

    [Header("Падение")]
    [Tooltip("Ускорение падения. Больше = быстрее разгоняется. 9.81 = реальная гравитация")]
    [SerializeField] private float gravity = 30f;
    [Tooltip("Максимальная скорость падения")]
    [SerializeField] private float maxFallSpeed = 40f;

    [Header("Резкая остановка (impact)")]
    [Tooltip("Небольшое проседание вниз при ударе")]
    [SerializeField] private float impactSquash = 0.08f;
    [Tooltip("Длительность проседания и возврата")]
    [SerializeField] private float impactDuration = 0.12f;

    [Header("Вращение при падении")]
    [SerializeField] private bool addRotation = true;
    [SerializeField] private Vector3 rotationSpeed = new Vector3(45f, 90f, 30f);

    [Header("Частицы")]
    [SerializeField] private ParticleSystem landParticlesPrefab;   // Частицы при ударе (дочерние к сегменту)
    [SerializeField] private float particleLifetime = 3f;

    [Header("Позиционирование частиц (локально к сегменту)")]
    [Tooltip("Локальная позиция частиц относительно сегмента")]
    [SerializeField] private Vector3 particleLocalPosition = new Vector3(-1.6f, -0.8f, -1.6f);
    [Tooltip("Локальный поворот частиц относительно сегмента")]
    [SerializeField] private Vector3 particleLocalRotation = new Vector3(0f, 90f, 0f);
    [Tooltip("Локальный масштаб частиц")]
    [SerializeField] private Vector3 particleLocalScale = Vector3.one;

    private List<Segment> segments = new List<Segment>();
    private Dictionary<Segment, Vector3> startPositions = new Dictionary<Segment, Vector3>();
    private Dictionary<Segment, Quaternion> startRotations = new Dictionary<Segment, Quaternion>();
    private bool isPlaying = false;

    public event Action<Vector3> SegmentLanded;

    private void Awake()
    {
        CollectSegments();

        gameObject.SetActive(false);
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(1);
        //StartFall();
    }

    private void OnEnable()
    {
        StartFall();
    }

    /// <summary>
    /// Находит все дочерние сегменты, запоминает стартовые позиции,
    /// поднимает на liftHeight по Y и отключает
    /// </summary>
    public void CollectSegments()
    {
        segments.Clear();
        startPositions.Clear();
        startRotations.Clear();

        Segment[] foundSegments = GetComponentsInChildren<Segment>(true);

        foreach (Segment segment in foundSegments)
        {
            // Запоминаем стартовую позицию и поворот
            startPositions[segment] = segment.transform.position;
            startRotations[segment] = segment.transform.rotation;

            segments.Add(segment);

            // Поднимаем на liftHeight по Y
            segment.transform.position = segment.transform.position + Vector3.up * liftHeight;

            // Отключаем объект
            segment.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Запускает поочерёдную анимацию падения всех сегментов на их стартовые позиции
    /// </summary>
    public void StartFall()
    {
        if (isPlaying) return;
        StartCoroutine(FallSequence());
    }

    private IEnumerator FallSequence()
    {
        isPlaying = true;

        foreach (Segment segment in segments)
        {
            if (segment == null) continue;

            // Включаем сегмент
            segment.gameObject.SetActive(true);

            Vector3 liftedPos = startPositions[segment] + Vector3.up * liftHeight;
            Vector3 targetPos = startPositions[segment];

            segment.transform.position = liftedPos;
            segment.transform.rotation = startRotations[segment];

            // Запускаем анимацию падения
            StartCoroutine(AnimateFall(segment, liftedPos, targetPos));

            yield return new WaitForSeconds(fallDelay);
        }

        isPlaying = false;
    }

    private IEnumerator AnimateFall(Segment segment, Vector3 startPos, Vector3 endPos)
    {
        float distance = Vector3.Distance(startPos, endPos);

        // Физика: S = (a * t^2) / 2, с ограничением по максимальной скорости
        float distanceToMaxSpeed = (maxFallSpeed * maxFallSpeed) / (2f * gravity);

        float timeToMaxSpeed;
        float timeAtMaxSpeed;
        float distanceAtMaxSpeed;

        if (distanceToMaxSpeed >= distance)
        {
            timeToMaxSpeed = Mathf.Sqrt(2f * distance / gravity);
            timeAtMaxSpeed = 0f;
            distanceAtMaxSpeed = distance;
        }
        else
        {
            timeToMaxSpeed = maxFallSpeed / gravity;
            distanceAtMaxSpeed = distanceToMaxSpeed;
            timeAtMaxSpeed = (distance - distanceToMaxSpeed) / maxFallSpeed;
        }

        float totalTime = timeToMaxSpeed + timeAtMaxSpeed;

        float elapsed = 0f;
        Quaternion startRot = segment.transform.rotation;
        float currentFallDistance = 0f;

        while (elapsed < totalTime)
        {
            if (segment == null) yield break;

            elapsed += Time.deltaTime;
            float tClamped = Mathf.Min(elapsed, totalTime);

            // Считаем пройденный путь физически корректно
            if (tClamped <= timeToMaxSpeed)
            {
                currentFallDistance = 0.5f * gravity * tClamped * tClamped;
            }
            else
            {
                float extraTime = tClamped - timeToMaxSpeed;
                currentFallDistance = distanceAtMaxSpeed + maxFallSpeed * extraTime;
            }

            currentFallDistance = Mathf.Min(currentFallDistance, distance);

            // Позиция
            float progress = currentFallDistance / distance;
            segment.transform.position = Vector3.Lerp(startPos, endPos, progress);

            // Вращение
            if (addRotation)
            {
                Quaternion spinRot = startRot * Quaternion.Euler(rotationSpeed * elapsed * progress);
                segment.transform.rotation = Quaternion.Slerp(spinRot, startRotations[segment], progress * progress);
            }

            yield return null;
        }

        if (segment == null) yield break;

        // Резкая остановка
        segment.transform.position = endPos;
        segment.transform.rotation = startRotations[segment];
        SegmentLanded?.Invoke(segment.transform.position);
        // Частицы удара — как дочерний объект сегмента
        SpawnLandParticles(segment);

        // Короткое проседание (impact squash)
        if (impactSquash > 0f)
        {
            yield return StartCoroutine(ImpactSquash(segment, endPos));
        }
    }

    /// <summary>
    /// Короткое проседание вниз при ударе с быстрым возвратом
    /// </summary>
    private IEnumerator ImpactSquash(Segment segment, Vector3 groundPos)
    {
        Vector3 squashedPos = groundPos + Vector3.down * impactSquash;
        float half = impactDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            if (segment == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            segment.transform.position = Vector3.Lerp(groundPos, squashedPos, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            if (segment == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            segment.transform.position = Vector3.Lerp(squashedPos, groundPos, t);
            yield return null;
        }

        if (segment != null)
            segment.transform.position = groundPos;
    }

    /// <summary>
    /// Спавнит частицы удара как дочерний объект сегмента
    /// с заданной локальной позицией, поворотом и масштабом
    /// </summary>
    private void SpawnLandParticles(Segment segment)
    {
        if (landParticlesPrefab == null) return;

        // Инстанцируем как дочерний объект сегмента
        ParticleSystem particles = Instantiate(landParticlesPrefab, segment.transform);

        // Применяем локальные трансформации как на скриншоте
        particles.transform.localPosition = particleLocalPosition;
        particles.transform.localRotation = Quaternion.Euler(particleLocalRotation);
        particles.transform.localScale = particleLocalScale;

        // Отвязываем от родителя, чтобы частицы остались на месте при проседании
        particles.transform.SetParent(null, true);

        particles.Play();

        // Удаляем через particleLifetime
        Destroy(particles.gameObject, 0.5f);
    }

    /// <summary>
    /// Возвращает все сегменты в исходное поднятое состояние (сброс)
    /// </summary>
    public void ResetAll()
    {
        StopAllCoroutines();
        isPlaying = false;

        foreach (Segment segment in segments)
        {
            if (segment == null) continue;

            segment.gameObject.SetActive(false);
            segment.transform.position = startPositions[segment] + Vector3.up * liftHeight;
            segment.transform.rotation = startRotations[segment];
        }
    }

#if UNITY_EDITOR
    // Рисуем gizmo в редакторе, чтобы было видно точку спавна частиц
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Segment[] foundSegments = GetComponentsInChildren<Segment>(true);
        foreach (Segment segment in foundSegments)
        {
            if (segment == null) continue;

            // Мировая позиция точки спавна частиц
            Vector3 worldPos = segment.transform.TransformPoint(particleLocalPosition);
            Gizmos.DrawWireSphere(worldPos, 0.15f);
            Gizmos.DrawLine(segment.transform.position, worldPos);
        }
    }
#endif
}