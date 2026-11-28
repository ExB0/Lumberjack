using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Audio
{
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private List<AudioSource> _musicSources;
        [SerializeField, Min(0f)] private float _fadeDuration = 1.2f;

        private AudioSource _currentMusic;
        private float[] _sourceVolumes;
        private Sequence _transition;
        private bool _isPaused;

        private void Awake()
        {
            int count = _musicSources != null ? _musicSources.Count : 0;
            _sourceVolumes = new float[count];

            for (int i = 0; i < count; i++)
            {
                if (_musicSources[i] != null)
                {
                    _sourceVolumes[i] = _musicSources[i].volume;
                }
            }
        }

        private void OnDisable()
        {
            _transition?.Kill();
            _transition = null;

            if (_musicSources != null)
            {
                foreach (AudioSource source in _musicSources)
                {
                    if (source != null)
                    {
                        source.Stop();
                    }
                }
            }

            _currentMusic = null;
            _isPaused = false;
        }

        public void PlayMusic(int index)
        {
            if (_musicSources == null || index < 0 || index >= _musicSources.Count)
            {
                Debug.LogError($"MusicPlayer: invalid music index {index}");
                return;
            }

            AudioSource target = _musicSources[index];
            if (target == null || target.clip == null)
            {
                return;
            }

            if (_currentMusic == target && (target.isPlaying || _isPaused))
            {
                return;
            }

            _transition?.Kill();
            _transition = DOTween.Sequence().SetUpdate(true);
            _currentMusic = target;
            target.volume = 0f;
            target.Play();

            if (_isPaused)
            {
                target.Pause();
            }

            foreach (AudioSource music in _musicSources)
            {
                if (music == null || music == target)
                {
                    continue;
                }

                AudioSource outgoing = music;
                _transition.Join(outgoing.DOFade(0f, _fadeDuration)
                    .OnComplete(() => outgoing.Stop()));
            }

            _transition.Join(target.DOFade(_sourceVolumes[index], _fadeDuration));
            _transition.OnComplete(() => _transition = null);

            if (_isPaused)
            {
                _transition.Pause();
            }
        }

        public void PauseMusic()
        {
            _isPaused = true;
            _transition?.Pause();

            if (_musicSources == null)
            {
                return;
            }

            foreach (AudioSource source in _musicSources)
            {
                if (source != null && source.isPlaying)
                {
                    source.Pause();
                }
            }
        }

        public void ResumeMusic()
        {
            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;

            if (_musicSources == null)
            {
                return;
            }

            foreach (AudioSource source in _musicSources)
            {
                if (source != null)
                {
                    source.UnPause();
                }
            }

            _transition?.Play();
        }
    }
}
