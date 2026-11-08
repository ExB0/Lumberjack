using System.Collections;
using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Light))]
public class LightFlickerDOTween : MonoBehaviour
{
    [Header("Настройки яркости")]
    public float minIntensity = 0f;
    public float maxIntensity = 2f;

    [Header("Тайминги (в секундах)")]
    [Tooltip("Минимальное время между мерцаниями")]
    public float minFlickerInterval = 0.05f;

    [Tooltip("Максимальное время между мерцаниями")]
    public float maxFlickerInterval = 0.3f;

    [Tooltip("Длительность перехода от одной яркости к другой")]
    public float fadeDuration = 0.05f;

    private Light pointLight;
    private Tween currentTween;
    private Coroutine flickerCoroutine;

    void Start()
    {
        pointLight = GetComponent<Light>();

        flickerCoroutine = StartCoroutine(FlickerRoutine());
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            float targetIntensity = Random.Range(minIntensity, maxIntensity);

            currentTween?.Kill();

            currentTween = pointLight.DOIntensity(targetIntensity, fadeDuration)
                .SetEase(Ease.Linear);

            float waitTime = Random.Range(minFlickerInterval, maxFlickerInterval);
            yield return new WaitForSeconds(waitTime);
        }
    }

    void OnDestroy()
    {
        if (flickerCoroutine != null)
            StopCoroutine(flickerCoroutine);

        currentTween?.Kill();
    }
}