using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public class ProximityVolumeManager : MonoBehaviour
    {
        private const float DecibelBase = 10f;
        private const float AmplitudeDecibelDivisor = 20f;

        [Header("Цель (кто приближается)")]
        [Tooltip("Назначьте объект, от которого измеряется расстояние до звука.")]
        [SerializeField] private Transform _target;

        [Header("Дистанция")]
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 15f;

        [Header("Громкость (в децибелах)")]
        [SerializeField] private float _maxVolumeDB = 0f;
        [SerializeField] private float _minVolumeDB = -40f;
        [SerializeField] private float _silenceThresholdDB = -70f;

        [SerializeField] private AnimationCurve _falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        [Header("Оптимизация")]
        [SerializeField] private bool _pauseWhenSilent = true;

        private class Entry
        {
            public Voiceover Voiceover;
            public bool Paused;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private bool _initialized;

        private void OnEnable()
        {
            _entries.RemoveAll(entry => entry.Voiceover == null || !entry.Voiceover.isActiveAndEnabled);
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

        private void OnRegistered(Voiceover voiceover)
        {
            if (voiceover == null)
            {
                return;
            }

            foreach (Entry existing in _entries)
            {
                if (existing.Voiceover == voiceover)
                {
                    return;
                }
            }

            var entry = new Entry { Voiceover = voiceover };
            _entries.Add(entry);

            if (_initialized)
            {
                voiceover.PlayOnRegistration();
            }
        }

        private void OnUnregistered(Voiceover voiceover)
        {
            _entries.RemoveAll(e => e.Voiceover == voiceover);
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
                var e = _entries[i];
                if (e.Voiceover == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(e.Voiceover.transform.position, targetPos);
                float t = Mathf.InverseLerp(_minDistance, _maxDistance, distance);
                float curveValue = _falloff.Evaluate(t);

                float volumeDB = Mathf.Lerp(_minVolumeDB, _maxVolumeDB, curveValue);
                if (_pauseWhenSilent && volumeDB <= _silenceThresholdDB)
                {
                    if (!e.Paused)
                    {
                        e.Voiceover.Stop();
                        e.Paused = true;
                    }
                }
                else
                {
                    if (e.Paused)
                    {
                        e.Voiceover.Play();
                        e.Paused = false;
                    }

                    e.Voiceover.SetVolume(Mathf.Pow(DecibelBase, volumeDB / AmplitudeDecibelDivisor));
                }
            }
        }
    }
}