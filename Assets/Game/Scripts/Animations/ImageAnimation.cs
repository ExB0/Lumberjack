using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ImageAnimation : MonoBehaviour
{
    [Header("Спрайты для анимации")]
    [SerializeField] private Sprite[] frames;

    [Header("Настройки")]
    [SerializeField] private float framesPerSecond = 12f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnStart = true;

    private Image image;
    private int currentFrameIndex;
    private float timer;
    private bool isPlaying;

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    private void Start()
    {
        if (playOnStart && frames != null && frames.Length > 0)
            Play();
    }

    private void Update()
    {
        if (isPlaying == false || frames == null || frames.Length == 0)
            return;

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
                currentFrameIndex = 0;
            else
            {
                isPlaying = false;
                return;
            }
        }
        image.sprite = frames[currentFrameIndex];
    }

    public void Play()
    {
        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning("Нет кадров для анимации!", this);
            return;
        }
        currentFrameIndex = 0;
        image.sprite = frames[0];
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
            isPlaying = true;
    }

    public void SetFrame(int index)
    {
        if (frames != null && index >= 0 && index < frames.Length)
        {
            currentFrameIndex = index;
            image.sprite = frames[index];
        }
    }

    public int GetCurrentFrameIndex() => currentFrameIndex;
    public bool IsPlaying() => isPlaying;
}