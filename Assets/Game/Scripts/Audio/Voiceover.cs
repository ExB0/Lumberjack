using UnityEngine;

namespace Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class Voiceover : MonoBehaviour
    {
        [Header("Звук")]
        [SerializeField] private AudioClip _clip;

        [Header("Громкость")]
        [Tooltip("Максимальная громкость этого звука (0..1). " +
                 "Громкость от расстояния будет умножаться на этот коэффициент.")]
        [SerializeField, Range(0f, 1f)] private float _maxVolume = 1f;

        [Header("Запуск")]
        [SerializeField] private bool _playOnStart = false;

        [Header("Рандомизация (только питч)")]
        [SerializeField] private bool _randomize = false;
        [SerializeField] private float _minPitch = 0.95f;
        [SerializeField] private float _maxPitch = 1.05f;

        private AudioSource _audioSource;
        private float _currentVolume = 1f;

        public bool IsPlaying => _audioSource != null && _audioSource.isPlaying;
        public bool PlayOnStart => _playOnStart;
        public float MaxVolume => _maxVolume;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;

            _audioSource.volume = _currentVolume * _maxVolume;
        }

        protected virtual void OnEnable() => AudioRegistry.Register(this);
        protected virtual void OnDisable() => AudioRegistry.Unregister(this);

        private void Start()
        {
            if (_playOnStart) Play();
        }

        public void Play()
        {
            if (_clip == null || _audioSource == null) return;

            _audioSource.pitch = _randomize ? Random.Range(_minPitch, _maxPitch) : 1f;

            if (_audioSource.loop)
            {
                _audioSource.clip = _clip;
                _audioSource.Play();
            }
            else
            {
                _audioSource.PlayOneShot(_clip, _audioSource.volume);
            }
        }

        public void Play(AudioClip clip)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.PlayOneShot(clip, _currentVolume * _maxVolume);
        }

        public void Stop()
        {
            if (_audioSource != null) _audioSource.Stop();
        }

        public void SetVolume(float volume01)
        {
            _currentVolume = Mathf.Clamp01(volume01);
            if (_audioSource != null)
                _audioSource.volume = _currentVolume * _maxVolume;
        }
    }
}