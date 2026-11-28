using System;
using UnityEngine;
using Audio;
using UnityEngine.SceneManagement;

namespace GameManagers
{
    public class SoundManager : MonoBehaviour
    {
        private const int DefaultMusicIndex = 0;
        private const int GameplayMusicIndex = 1;
        private const string MenuSceneName = "MainMenu";

        [Header("Services")]
        [SerializeField] private AudioSettingsManager _audioSettings;

        [SerializeField] private MusicPlayer _musicPlayer;

        [SerializeField] private SoundEffects _soundEffects;

        private bool _initialized;

        public event Action<float> VolumeChanged
        {
            add
            {
                if (_audioSettings != null)
                {
                    _audioSettings.VolumeChanged += value;
                }
            }
            remove
            {
                if (_audioSettings != null)
                {
                    _audioSettings.VolumeChanged -= value;
                }
            }
        }

        public event Action<bool> SoundEnabledChanged
        {
            add
            {
                if (_audioSettings != null)
                {
                    _audioSettings.SoundEnabledChanged += value;
                }
            }
            remove
            {
                if (_audioSettings != null)
                {
                    _audioSettings.SoundEnabledChanged -= value;
                }
            }
        }

        public static SoundManager Instance { get; private set; }
        public float CurrentVolume => _audioSettings != null ? _audioSettings.CurrentVolume : 1f;
        public bool IsSoundEnabled => _audioSettings != null ? _audioSettings.IsSoundEnabled : true;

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
            {
                _audioSettings.LoadSettings();
            }

            _initialized = true;
            PlaySceneMusic(SceneManager.GetActiveScene());
        }

        private void OnEnable()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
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
            {
                _soundEffects.PlayUiSound(clip);
            }
        }

        public void PlayUnloadSound()
        {
            if (_soundEffects != null)
            {
                _soundEffects.PlayUnloadSound();
            }
        }

        public void PlayAmbience(AudioSource source)
        {
            if (source != null && source.isActiveAndEnabled && source.clip != null && !source.isPlaying)
            {
                source.Play();
            }
        }

        public void PlayFootstepSound(AudioClip clip, float volume, float pitch)
        {
            if (_soundEffects != null)
            {
                _soundEffects.PlayFootstepSound(clip, volume, pitch);
            }
        }

        public void StopFootstepSound()
        {
            if (_soundEffects != null)
            {
                _soundEffects.StopFootstepSound();
            }
        }

        private void PlaySceneMusic(Scene scene)
        {
            if (_musicPlayer != null)
            {
                _musicPlayer.PlayMusic(scene.name == MenuSceneName
                                ? DefaultMusicIndex
                                : GameplayMusicIndex);
            }
        }

        private void ValidateServices()
        {
            if (_audioSettings == null)
            {
                Debug.LogError("SoundManager: AudioSettingsManager не назначен в инспекторе!");
            }

            if (_musicPlayer == null)
            {
                Debug.LogError("SoundManager: MusicPlayer не назначен в инспекторе!");
            }

            if (_soundEffects == null)
            {
                Debug.LogError("SoundManager: SoundEffectsPlayer не назначен в инспекторе!");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_initialized && mode == LoadSceneMode.Single)
            {
                PlaySceneMusic(scene);
            }
        }
    }
}
