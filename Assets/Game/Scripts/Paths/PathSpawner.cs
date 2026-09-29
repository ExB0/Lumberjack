using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace Paths
{
    public class PathSpawner : MonoBehaviour
    {
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;

        [Header("Префабы")]
        [SerializeField] private GameObject[] segmentPrefabs;

        [Header("Партиклы")]
        [SerializeField] private ParticleSystem landParticlePrefab;

        [Header("Настройки")]
        [SerializeField] private int segmentCount = 10;
        [SerializeField] private float spawnHeight = 3f;
        [SerializeField] private float fallDuration = 0.35f;
        [SerializeField] private float delayBetween = 0.15f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2);
            Play();
        }

        public void Play()
        {
            for (int i = 0; i < segmentCount; i++)
            {
                ScheduleSegment(i);
            }
        }

        private void ScheduleSegment(int index)
        {
            float delay = index * delayBetween;
            DOVirtual.DelayedCall(delay, () => SpawnSegment(index));
        }

        private void SpawnSegment(int index)
        {
            Vector3 start = pointA.position;
            Vector3 end = pointB.position;

            float t = (index + 0.5f) / segmentCount;
            Vector3 targetPos = Vector3.Lerp(start, end, t);
            Vector3 spawnPos = targetPos + Vector3.up * spawnHeight;

            GameObject seg = CreateSegment(spawnPos);

            AnimateFall(seg, targetPos);
        }

        private GameObject CreateSegment(Vector3 spawnPos)
        {
            GameObject prefab = GetRandomPrefab();
            GameObject seg = Instantiate(prefab, spawnPos, Quaternion.identity);
            seg.transform.SetParent(transform);
            seg.SetActive(false);
            seg.SetActive(true);

            return seg;
        }

        private GameObject GetRandomPrefab()
        {
            return segmentPrefabs[Random.Range(0, segmentPrefabs.Length)];
        }


        private void AnimateFall(GameObject seg, Vector3 targetPos)
        {
            seg.transform
                .DOMove(targetPos, fallDuration)
                .SetEase(Ease.InQuad)
                .OnComplete(() => OnSegmentLanded(seg, targetPos));
        }

        private void OnSegmentLanded(GameObject seg, Vector3 targetPos)
        {
            SpawnParticle(targetPos);
            AnimateBounce(seg, targetPos);
        }

        private void AnimateBounce(GameObject seg, Vector3 targetPos)
        {
            seg.transform
                .DOMove(targetPos + Vector3.up * 0.15f, 0.1f)
                .SetLoops(2, LoopType.Yoyo);
        }

        private void SpawnParticle(Vector3 position)
        {
            if (landParticlePrefab == null)
                return;

            ParticleSystem particle = Instantiate(landParticlePrefab, position, Quaternion.identity);
            Destroy(particle.gameObject, GetParticleLifetime(particle));
        }

        private float GetParticleLifetime(ParticleSystem particle)
        {
            return particle.main.duration + particle.main.startLifetime.constantMax;

        }
    }
}