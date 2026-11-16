using System;
using UnityEngine;
using Audio;

namespace GameManagers
{
    public class SoundManager : MonoBehaviour
    {
        private const int DefaultMusicIndex = 0;

        public static SoundManager Instance { get; private set; }

        [Header("Services")]
        [SerializeField] private AudioSettingsManager _audioSettings;
        [SerializeField] private MusicPlayer _musicPlayer;
        [SerializeField] private SoundEffects _soundEffects;

        public float CurrentVolume => _audioSettings != null ? _audioSettings.CurrentVolume : 1f;
        public bool IsSoundEnabled => _audioSettings != null ? _audioSettings.IsSoundEnabled : true;

        public event Action<float> VolumeChanged
        {
            add
            {
                if (_audioSettings != null)
                    _audioSettings.VolumeChanged += value;
            }
            remove
            {
                if (_audioSettings != null)
                    _audioSettings.VolumeChanged -= value;
            }
        }

        public event Action<bool> SoundEnabledChanged
        {
            add
            {
                if (_audioSettings != null)
                    _audioSettings.SoundEnabledChanged += value;
            }
            remove
            {
                if (_audioSettings != null)
                    _audioSettings.SoundEnabledChanged -= value;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            ValidateServices();
        }

        private void Start()
        {
            if (_audioSettings != null)
                _audioSettings.LoadSettings();

            if (_musicPlayer != null)
                _musicPlayer.PlayMusic(DefaultMusicIndex);
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayMusic(int index)
        {
            if (_musicPlayer == null)
            {
                Debug.LogError("SoundManager: MusicPlayer не назначен!");
                return;
            }
            _musicPlayer.PlayMusic(index);
        }

        public void PauseMusic()
        {
            if (_musicPlayer == null)
            {
                Debug.LogError("SoundManager: MusicPlayer не назначен!");
                return;
            }
            _musicPlayer.PauseMusic();
        }

        public void ResumeMusic()
        {
            if (_musicPlayer == null)
            {
                Debug.LogError("SoundManager: MusicPlayer не назначен!");
                return;
            }
            _musicPlayer.ResumeMusic();
        }

        public void SetVolume(float value)
        {
            if (_audioSettings == null)
            {
                Debug.LogError("SoundManager: AudioSettingsManager не назначен!");
                return;
            }
            _audioSettings.SetVolume(value);
        }

        public void SetSoundEnabled(bool value)
        {
            if (_audioSettings == null)
            {
                Debug.LogError("SoundManager: AudioSettingsManager не назначен!");
                return;
            }
            _audioSettings.SetSoundEnabled(value);
        }

        public void PlayWinSound()
        {
            if (_soundEffects == null)
            {
                Debug.LogError("SoundManager: SoundEffectsPlayer не назначен!");
                return;
            }
            _soundEffects.PlayWinSound();
        }

        public void PlayCollectSound()
        {
            if (_soundEffects == null)
            {
                Debug.LogError("SoundManager: SoundEffectsPlayer не назначен!");
                return;
            }
            _soundEffects.PlayCollectSound();
        }

        public void PlayHitSound(AudioClip clip)
        {
            if (_soundEffects == null)
            {
                Debug.LogError("SoundManager: SoundEffectsPlayer не назначен!");
                return;
            }
            _soundEffects.PlayHitSound(clip);
        }

        public void PlayUiSound(AudioClip clip)
        {
            if (_soundEffects != null)
                _soundEffects.PlayUiSound(clip);
        }

        private void ValidateServices()
        {
            if (_audioSettings == null)
                Debug.LogError("SoundManager: AudioSettingsManager не назначен в инспекторе!");

            if (_musicPlayer == null)
                Debug.LogError("SoundManager: MusicPlayer не назначен в инспекторе!");

            if (_soundEffects == null)
                Debug.LogError("SoundManager: SoundEffectsPlayer не назначен в инспекторе!");
        }
    }
}
