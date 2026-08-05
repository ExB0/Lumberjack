using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace GameManagers
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }


        [Header("Music Sources")]
        [SerializeField] private List<AudioSource> _musicSources;

        [Header("Sounds")]
        [SerializeField] private AudioSource _winSound;
        [SerializeField] private AudioSource _loseSound;

        [Header("Mixer")]
        [SerializeField] private AudioMixer _audioMixer;


        private AudioSource _currentMusic;


        public event Action<float> OnVolumeChanged;
        public event Action<bool> OnMuteChanged;


        private const string VolumeKey = "MusicVolume";
        private const string EnabledKey = "MusicEnabled";


        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }


            Instance = this;

            DontDestroyOnLoad(gameObject);
        }


        private void Start()
        {
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            bool enabled = PlayerPrefs.GetInt(EnabledKey, 1) == 1;


            ApplyVolume(volume);
            ApplyMute(enabled);

            PlayMusic(0);
        }


        public void PlayMusic(int index)
        {
            if (index < 0 || index >= _musicSources.Count)
            {
                Debug.LogError("Wrong music index");
                return;
            }


            AudioSource target = _musicSources[index];


            if (_currentMusic == target)
                return;


            foreach (AudioSource music in _musicSources)
            {
                if (music == null)
                    continue;


                if (music == target)
                {
                    music.Play();
                    _currentMusic = music;
                }
                else
                {
                    music.Stop();
                }
            }
        }



        public void PauseMusic()
        {
            if (_currentMusic != null)
                _currentMusic.Pause();
        }


        public void ResumeMusic()
        {
            if (_currentMusic != null)
                _currentMusic.UnPause();
        }



        public void SetVolume(float value)
        {
            value = Mathf.Clamp01(value);


            ApplyVolume(value);


            PlayerPrefs.SetFloat(VolumeKey, value);
            PlayerPrefs.Save();
        }



        public void SetMusicEnabled(bool value)
        {
            ApplyMute(value);


            PlayerPrefs.SetInt(
                EnabledKey,
                value ? 1 : 0
            );

            PlayerPrefs.Save();
        }



        public float GetVolume()
        {
            return PlayerPrefs.GetFloat(VolumeKey, 1f);
        }



        public bool IsMusicEnabled()
        {
            return PlayerPrefs.GetInt(EnabledKey, 1) == 1;
        }



        private void ApplyVolume(float value)
        {
            if (_audioMixer == null)
                return;


            value = Mathf.Clamp(value, 0.0001f, 1f);


            float db = Mathf.Log10(value) * 20f;


            _audioMixer.SetFloat("MusicVolume", db);
            _audioMixer.SetFloat("SFXVolume", db);


            OnVolumeChanged?.Invoke(value);
        }



        private void ApplyMute(bool enabled)
        {
            if (_audioMixer == null)
                return;


            float db = enabled ? 0f : -80f;


            _audioMixer.SetFloat("MusicVolume", db);
            _audioMixer.SetFloat("SFXVolume", db);


            OnMuteChanged?.Invoke(enabled);
        }



        public void PlayWinSound()
        {
            if (_winSound != null)
                _winSound.Play();
        }



        public void PlayLoseSound()
        {
            if (_loseSound != null)
                _loseSound.Play();
        }
    }
}