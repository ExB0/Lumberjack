using Audio;
using Paths;
using Spawners;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(FloorFallController))]
public class BridgeSoundController : MonoBehaviour
{
    [Header("Пулы звуков")]
    [SerializeField] private AudioPool _rumblePool;
    [SerializeField] private Voiceover _burstsPool;

    private FloorFallController _floorFallController;

    private bool _isPlaying = false;
    private Coroutine _stopSoundCoroutine;

    private void Awake()
    {
        _floorFallController = GetComponent<FloorFallController>();
    }

    private void OnEnable()
    {
        _isPlaying = false;
        _floorFallController.SegmentLanded += Move;
        _floorFallController.SegmentLandedEnd += StopSound;
    }

    private void OnDisable()
    {
        _floorFallController.SegmentLanded -= Move;
        _floorFallController.SegmentLandedEnd -= StopSound;

        if (_stopSoundCoroutine != null)
            StopCoroutine(_stopSoundCoroutine);
    }

    private void Move(Segment segment)
    {
        if (segment == null) 
            return;

        if (_rumblePool != null)
        {
            _rumblePool.PlayAt(segment.transform.position);
        }

        if (_isPlaying == false)
            return;

        if (_burstsPool != null)
        {
            _burstsPool.Play();
        }

        _isPlaying = true;
    }

    private void StopSound(Segment _)
    {
        if (_stopSoundCoroutine != null)
            StopCoroutine(_stopSoundCoroutine);

        _stopSoundCoroutine = StartCoroutine(WaitEndSpray());
    }

    private IEnumerator WaitEndSpray()
    {
        yield return new WaitForSeconds(2);

        _burstsPool.Stop();

        _isPlaying = false;
    }
}