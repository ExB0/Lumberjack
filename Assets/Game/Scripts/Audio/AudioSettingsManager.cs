using System;
using UnityEngine;

namespace Audio
{
    public class AudioSettingsManager : MonoBehaviour
    {
        private const string VolumeKey = "MusicVolume";
        private const string EnabledKey = "MusicEnabled";
        private const float DefaultVolume = 1f;
        private const int DefaultEnabled = 1;

        private float _currentVolume = DefaultVolume;
        private bool _isSoundEnabled = true;

        public event Action<float> VolumeChanged;

        public event Action<bool> SoundEnabledChanged;

        public float CurrentVolume => _currentVolume;

        public bool IsSoundEnabled => _isSoundEnabled;

        public void LoadSettings()
        {
            _currentVolume = ReadSavedVolume();
            _isSoundEnabled = ReadSavedEnabled();
            ApplyOutputVolume();
            VolumeChanged?.Invoke(_currentVolume);
            SoundEnabledChanged?.Invoke(_isSoundEnabled);
        }

        public void SetVolume(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return;
            }

            _currentVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, _currentVolume);
            ApplyOutputVolume();
            VolumeChanged?.Invoke(_currentVolume);
        }

        public void SetSoundEnabled(bool value)
        {
            _isSoundEnabled = value;
            PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
            ApplyOutputVolume();
            SoundEnabledChanged?.Invoke(_isSoundEnabled);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedVolume()
        {
            AudioListener.volume = ReadSavedEnabled() ? ReadSavedVolume() : 0f;
        }

        private static float ReadSavedVolume()
        {
            float volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
            return float.IsNaN(volume) || float.IsInfinity(volume) ? DefaultVolume : Mathf.Clamp01(volume);
        }

        private static bool ReadSavedEnabled()
        {
            return PlayerPrefs.GetInt(EnabledKey, DefaultEnabled) == DefaultEnabled;
        }

        private void ApplyOutputVolume()
        {
            AudioListener.volume = _isSoundEnabled ? _currentVolume : 0f;
        }
    }
}