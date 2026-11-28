using UnityEngine;


namespace Animations
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimation : MonoBehaviour
    {
        [Header("Ñïðàéòû äëÿ àíèìàöèè")]
        [SerializeField] private Sprite[] frames;

        [Header("Íàñòðîéêè")]
        [SerializeField] private float framesPerSecond = 12f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool playOnStart = true;

        private SpriteRenderer spriteRenderer;
        private int currentFrameIndex = 0;
        private float timer = 0f;
        private bool isPlaying = false;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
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
            if (!isPlaying || frames == null || frames.Length == 0)
            {
                return;
            }

            timer += Time.deltaTime;
            float frameDuration = 1f / framesPerSecond;

            if (timer >= frameDuration)
            {
                timer -= frameDuration;
                NextFrame();
            }
        }

        private void NextFrame()
        {
            currentFrameIndex++;
            if (currentFrameIndex >= frames.Length)
            {
                if (loop)
                {
                    currentFrameIndex = 0;
                }
                else
                {
                    isPlaying = false;
                    return;
                }
            }
            spriteRenderer.sprite = frames[currentFrameIndex];
        }

        public void Play()
        {
            if (frames == null || frames.Length == 0)
            {
                Debug.LogWarning("Íåò êàäðîâ äëÿ àíèìàöèè!", this);
                return;
            }
            currentFrameIndex = 0;
            spriteRenderer.sprite = frames[0];
            timer = 0f;
            isPlaying = true;
        }

        public void Stop()
        {
            isPlaying = false;
        }

        public void Pause()
        {
            isPlaying = false;
        }

        public void Resume()
        {
            if (frames != null && frames.Length > 0)
            {
                isPlaying = true;
            }
        }

        public void SetFrame(int index)
        {
            if (frames != null && index >= 0 && index < frames.Length)
            {
                currentFrameIndex = index;
                spriteRenderer.sprite = frames[index];
            }
        }

        public int GetCurrentFrameIndex() => currentFrameIndex;

        public bool IsPlaying() => isPlaying;
    }
}