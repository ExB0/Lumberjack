using Audio;
using Paths;
using System.Collections;
using UnityEngine;

public class PositionChanginger : MonoBehaviour
{
    [SerializeField] private Voiceover _rumble;
    [SerializeField] private Voiceover _bursts;

    private FloorFallController _floorFallController;
    private bool _isPlaying = false;

    private void Awake()
    {
        _floorFallController = GetComponent<FloorFallController>();
    }

    private void OnEnable()
    {
        _floorFallController.SegmentLanded += Move;
        _floorFallController.SegmentLandedEnd += StopSound;
    }

    private void OnDisable()
    {
        _floorFallController.SegmentLanded -= Move;
        _floorFallController.SegmentLandedEnd -= StopSound;
    }

    private void Move(Segment segment)
    {
        Debug.Log($"Segment {segment.name} landed. Playing sound.");

        if (_rumble != null)
        {
            _rumble.transform.localPosition = segment.transform.position;
            _rumble.Play();
        }

        if (_isPlaying == false) 
            return;

        if (_rumble != null)
        {
            _bursts.transform.localPosition = segment.transform.position;
            _bursts.Play();
        }

        _isPlaying = true;
    }

    private void StopSound(Segment _)
    {
        StartCoroutine(WaitEndSpray());
    }

    private IEnumerator WaitEndSpray()
    {
        yield return new WaitForSeconds(2);

        if (_bursts != null)
        {
            _bursts.transform.localPosition = Vector3.zero;
            _bursts.Stop();
        }

        _isPlaying = false;
    }
}