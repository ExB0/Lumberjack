using System.Collections;
using DG.Tweening;
using UnityEngine;

public class PathSpawner : MonoBehaviour
{
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;

    [Header("Префабы")]
    [SerializeField] private GameObject[] segmentPrefabs;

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
        Vector3 start = pointA.position;
        Vector3 end = pointB.position;

        for (int i = 0; i < segmentCount; i++)
        {
            float t = (i + 0.5f) / segmentCount;
            Vector3 targetPos = Vector3.Lerp(start, end, t);
            Vector3 spawnPos = targetPos + Vector3.up * spawnHeight;

            GameObject prefab = segmentPrefabs[Random.Range(0, segmentPrefabs.Length)];

            var seg = Instantiate(prefab, spawnPos, Quaternion.identity);
            seg.SetActive(false);

            float delay = i * delayBetween;

            DOVirtual.DelayedCall(delay, () =>
            {
                seg.SetActive(true);

                seg.transform
                    .DOMove(targetPos, fallDuration)
                    .SetEase(Ease.InQuad)
                    .OnComplete(() =>
                    {
                        seg.transform
                            .DOMove(targetPos + Vector3.up * 0.15f, 0.1f)
                            .SetLoops(2, LoopType.Yoyo);
                    });
            });
        }
    }
}