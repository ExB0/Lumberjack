using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public class ProximityVolumeManager : MonoBehaviour
    {
        [Header("Цель (кто приближается)")]
        [Tooltip("Оставь пустым — скрипт найдёт объект по тегу")]
        [SerializeField] private Transform _target;

        [Header("Дистанция")]
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 15f;

        [Header("Громкость (в децибелах)")]
        [SerializeField] private float _maxVolumeDB = 0f;
        [SerializeField] private float _minVolumeDB = -40f;
        [SerializeField] private float _silenceThresholdDB = -70f;

        [Header("Глобальная громкость (0..1)")]
        [SerializeField, Range(0f, 1f)] private float _globalVolume;

        [SerializeField] private AnimationCurve _falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        [Header("Оптимизация")]
        [SerializeField] private bool _pauseWhenSilent = true;

        public float GlobalVolume => _globalVolume;

        private class Entry
        {
            public Voiceover Voiceover;
            public bool Paused;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private bool _initialized;

        private void Awake()
        {
            float volume = PlayerPrefs.GetFloat("MusicVolume", 1f);
            bool enabled = PlayerPrefs.GetInt("MusicEnabled", 1) == 1;
            _globalVolume = enabled ? Mathf.Clamp01(volume) : 0f;
        }

        private void OnEnable()
        {
            AudioRegistry.OnRegistered += HandleRegistered;
            AudioRegistry.OnUnregistered += HandleUnregistered;

            foreach (var v in AudioRegistry.All)
                HandleRegistered(v);
        }

        private void OnDisable()
        {
            AudioRegistry.OnRegistered -= HandleRegistered;
            AudioRegistry.OnUnregistered -= HandleUnregistered;
        }

        private void Start()
        {
            if (_target == null)
            {
                Debug.LogWarning($"[ProximityVolumeManager] {name}: цель не задана.", this);
                return;
            }

            _initialized = true;

            foreach (var entry in _entries)
            {
                if (entry.Voiceover.PlayOnStart)
                    entry.Voiceover.Play();

                entry.Voiceover.SetVolume(0f);
                entry.Paused = false;
            }
        }

        private void HandleRegistered(Voiceover voiceover)
        {
            if (voiceover == null) return;

            foreach (var e in _entries)
                if (e.Voiceover == voiceover)
                    return;

            var entry = new Entry { Voiceover = voiceover, Paused = true };
            _entries.Add(entry);

            if (_initialized)
            {
                voiceover.Play();
                voiceover.SetVolume(0f);
                entry.Paused = false;
            }
        }

        private void HandleUnregistered(Voiceover voiceover)
        {
            _entries.RemoveAll(e => e.Voiceover == voiceover);
        }

        private void Update()
        {
            if (_target == null) return;
            Vector3 targetPos = _target.position;

            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Voiceover == null) continue;

                float distance = Vector3.Distance(e.Voiceover.transform.position, targetPos);
                float t = Mathf.InverseLerp(_minDistance, _maxDistance, distance);
                float curveValue = _falloff.Evaluate(t);

                float volumeDB = Mathf.Lerp(_minVolumeDB, _maxVolumeDB, curveValue);
                float distanceLinear = Mathf.Pow(10f, volumeDB / 20f);

                float effectiveLinear = distanceLinear * _globalVolume;

                float effectiveDB = 20f * Mathf.Log10(Mathf.Max(effectiveLinear, 1e-6f));

                if (_pauseWhenSilent && effectiveDB <= _silenceThresholdDB)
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

                    e.Voiceover.SetVolume(effectiveLinear);
                }
            }
        }
    }
}