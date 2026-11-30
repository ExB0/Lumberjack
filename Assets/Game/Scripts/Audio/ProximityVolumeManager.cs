using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public class ProximityVolumeManager : MonoBehaviour
    {
        private const float DecibelBase = 10f;
        private const float AmplitudeDecibelDivisor = 20f;

        [SerializeField] private Transform _target;
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 15f;
        [SerializeField] private float _maxVolumeDB = 0f;
        [SerializeField] private float _minVolumeDB = -40f;
        [SerializeField] private float _silenceThresholdDB = -70f;
        [SerializeField] private AnimationCurve _falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        [SerializeField] private bool _pauseWhenSilent = true;

        private readonly List<ProximityVoice> _entries = new();

        private bool _initialized;

        private void OnEnable()
        {
            _entries.RemoveAll(entry => 
            entry.Voiceover == null || !entry.Voiceover.isActiveAndEnabled);

            AudioRegistry.Registered += OnRegistered;
            AudioRegistry.Unregistered += OnUnregistered;

            foreach (Voiceover voiceover in AudioRegistry.All)
            {
                OnRegistered(voiceover);
            }
        }

        private void OnDisable()
        {
            AudioRegistry.Registered -= OnRegistered;
            AudioRegistry.Unregistered -= OnUnregistered;
        }

        private void Start()
        {
            if (_target == null)
            {
                Debug.LogWarning($"[ProximityVolumeManager] {name}: цель не задана.", this);
                return;
            }

            _initialized = true;
        }

        private void Update()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 targetPos = _target.position;

            for (int i = 0; i < _entries.Count; i++)
            {
                var proximityVoice = _entries[i];

                if (proximityVoice.Voiceover == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(proximityVoice.Voiceover.transform.position, targetPos);
                float t = Mathf.InverseLerp(_minDistance, _maxDistance, distance);
                float curveValue = _falloff.Evaluate(t);

                float volumeDB = Mathf.Lerp(_minVolumeDB, _maxVolumeDB, curveValue);

                if (_pauseWhenSilent && volumeDB <= _silenceThresholdDB)
                {
                    if (!proximityVoice.Paused)
                    {
                        proximityVoice.Voiceover.Stop();
                        proximityVoice.SetPaused(true);
                    }
                }
                else
                {
                    if (proximityVoice.Paused)
                    {
                        proximityVoice.Voiceover.Play();
                        proximityVoice.SetPaused(false);
                    }

                    proximityVoice.Voiceover.SetVolume(Mathf.Pow(DecibelBase, volumeDB / AmplitudeDecibelDivisor));
                }
            }
        }

        private void OnRegistered(Voiceover voiceover)
        {
            if (voiceover == null)
            {
                return;
            }

            foreach (ProximityVoice existing in _entries)
            {
                if (existing.Voiceover == voiceover)
                {
                    return;
                }
            }

            var entry = new ProximityVoice(voiceover);

            _entries.Add(entry);

            if (_initialized)
            {
                voiceover.PlayOnRegistration();
            }
        }

        private void OnUnregistered(Voiceover voiceover)
        {
            _entries.RemoveAll(proximityVoice => proximityVoice.Voiceover == voiceover);
        }
    }
}