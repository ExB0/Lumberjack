using Audio;
using Paths;
using System.Collections;
using UnityEngine;

namespace Paths
{
    public class PositionChanginger : MonoBehaviour
    {
        private const float SprayEndDelaySeconds = 2f;
        private readonly WaitForSeconds SprayEndDelay = new WaitForSeconds(SprayEndDelaySeconds);

        [SerializeField] private Voiceover _rumble;
        [SerializeField] private Voiceover _bursts;

        private FloorFallController _floorFallController;
        private bool _isPlaying = false;

        private void Awake()
        {
            _floorFallController = GetComponent<FloorFallController>();

            StartCoroutine(WaitEndSpray());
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
            if (_rumble != null)
            {
                _rumble.transform.localPosition = segment.transform.localPosition;
                _rumble.Play();
            }

            if (_isPlaying == false)
            {
                return;
            }

            if (_bursts != null)
            {
                _bursts.transform.localPosition = segment.transform.localPosition;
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
            yield return SprayEndDelay;

            if (_bursts != null)
            {
                _bursts.transform.localPosition = Vector3.zero;
                _rumble.transform.localPosition = Vector3.zero;
                _bursts.Stop();
            }

            _isPlaying = false;
        }
    }
}
