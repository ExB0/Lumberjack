using UnityEngine;
using UnityEngine.UI;
using GameManagers;


namespace GameUI
{
    public class SoundSettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private Toggle _musicToggle;



        private void Start()
        {
            if (SoundManager.Instance == null)
                return;


            _volumeSlider.value =
                SoundManager.Instance.GetVolume();


            _musicToggle.isOn =
                SoundManager.Instance.IsMusicEnabled();



            _volumeSlider.onValueChanged.AddListener(ChangeVolume);

            _musicToggle.onValueChanged.AddListener(ChangeMusic);
        }



        private void ChangeVolume(float value)
        {
            SoundManager.Instance.SetVolume(value);
        }



        private void ChangeMusic(bool value)
        {
            SoundManager.Instance.SetMusicEnabled(value);
        }



        private void OnDestroy()
        {
            if (_volumeSlider != null)
                _volumeSlider.onValueChanged.RemoveListener(ChangeVolume);


            if (_musicToggle != null)
                _musicToggle.onValueChanged.RemoveListener(ChangeMusic);
        }
    }
}