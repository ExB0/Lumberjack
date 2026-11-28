using UnityEngine;
using UnityEngine.UI;

namespace Animations
{
    [RequireComponent(typeof(Image))]
    public class ImageAnimation : MonoBehaviour
    {
        [Header("������� ��� ��������")]
        [SerializeField] private Sprite[] frames;

        [Header("���������")]
        [SerializeField] private float framesPerSecond = 12f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool playOnStart = true;

        private Image _image;
        private int _currentFrameIndex;
        private float _timer;
        private bool _isPlaying;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        private void Start()
        {
            if (playOnStart && frames != null && frames.Length > 0)
            {
                Play();
            }
        }

        private void Update()
        {
            if (_isPlaying == false || frames == null || frames.Length == 0)
            {
                return;
            }

            _timer += Time.deltaTime;
            float frameDuration = 1f / framesPerSecond;

            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                NextFrame();
            }
        }

        private void NextFrame()
        {
            _currentFrameIndex++;
            if (_currentFrameIndex >= frames.Length)
            {
                if (loop)
                {
                    _currentFrameIndex = 0;
                }
                else
                {
                    _isPlaying = false;
                    return;
                }
            }
            _image.sprite = frames[_currentFrameIndex];
        }

        public void Play()
        {
            if (frames == null || frames.Length == 0)
            {
                Debug.LogWarning("��� ������ ��� ��������!", this);
                return;
            }
            _currentFrameIndex = 0;
            _image.sprite = frames[0];
            _timer = 0f;
            _isPlaying = true;
        }

        public void Stop()
        {
            _isPlaying = false;
        }

        public void Pause()
        {
            _isPlaying = false;
        }

        public void Resume()
        {
            if (frames != null && frames.Length > 0)
            {
                _isPlaying = true;
            }
        }

        public void SetFrame(int index)
        {
            if (frames != null && index >= 0 && index < frames.Length)
            {
                _currentFrameIndex = index;
                _image.sprite = frames[index];
            }
        }

        public int GetCurrentFrameIndex() => _currentFrameIndex;
        public bool IsPlaying() => _isPlaying;
    }
}