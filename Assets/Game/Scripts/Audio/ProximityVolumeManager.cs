using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public class ProximityVolumeManager : MonoBehaviour
    {
        [Header("÷ель (кто приближаетс€)")]
        [Tooltip("ќставь пустым Ч скрипт найдЄт объект по тегу")]
        [SerializeField] private Transform _target;

        [Header("ƒистанци€")]
        [SerializeField] private float _minDistance = 2f;
        [SerializeField] private float _maxDistance = 15f;

        [Header("√ромкость (в децибелах)")]
        [SerializeField] private float _maxVolumeDB = 0f;
        [SerializeField] private float _minVolumeDB = -40f;
        [SerializeField] private float _silenceThresholdDB = -70f;

        [SerializeField] private AnimationCurve _falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        [Header("ќптимизаци€")]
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
                Debug.LogWarning($"[ProximityVolumeManager] {name}: цель с тегом '{_target}' не найдена.", this);
                return;
            }

            _initialized = true;

            foreach (var entry in _entries)
            {
                // ”брали SetLoop(true) Ч теперь это настраиваетс€ в AudioSource
                if (entry.Voiceover.PlayOnStart)
                {
                    entry.Voiceover.Play();
                }

                entry.Voiceover.SetVolume(0f); // 0f вместо _minVolume
                entry.Paused = false;
            }
        }

        private void HandleRegistered(Voiceover voiceover)
        {
            if (voiceover == null) return;

            foreach (var e in _entries)
                if (e.Voiceover == voiceover) return;

            var entry = new Entry { Voiceover = voiceover, Paused = true };
            _entries.Add(entry);

            if (_initialized)
            {
                // ”брали SetLoop(true)
                voiceover.Play();
                voiceover.SetVolume(0f); // 0f вместо _minVolume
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
                float volumeLinear = Mathf.Pow(10f, volumeDB / 20f);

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

                    e.Voiceover.SetVolume(volumeLinear);
                }
            }
        }
    }
}