namespace YG
{
    using System;
    using UnityEngine;

    public static partial class YG2
    {
        public static Action<bool> onPauseGame;
        private static bool pauseGame;
        private static bool modalPause;
        private static bool resumeGameplayOnFocus;
        private static (bool timeScale, bool audio, bool cursor, bool eventSystem) platformEffects;

        public static bool isPauseGame => pauseGame || modalPause;
#if !UNITY_EDITOR && InterstitialAdv_yg && YandexGamesPlatform_yg
        private static bool firstPauseGameForInterAdvEvent;
        private static bool firstPauseGameForInterAdvEventComplete;
#endif
        public static void PauseGame(bool pause, bool editTimeScale, bool editAudioPause, bool editCursor, bool editEventSystem)
        {
            if (pause == pauseGame)
                return;

#if !UNITY_EDITOR && InterstitialAdv_yg && YandexGamesPlatform_yg
            if (!firstPauseGameForInterAdvEventComplete)
            {
                if (!firstPauseGameForInterAdvEvent && pause)
                {
                    if (Time.unscaledTime < 5)
                    {
                        firstPauseGameForInterAdvEvent = true;
                        Insides.YGInsides.OpenInterAdv();
                        return;
                    }
                    else firstPauseGameForInterAdvEventComplete = true;
                }

                if (firstPauseGameForInterAdvEvent && !pause)
                {
                    firstPauseGameForInterAdvEventComplete = true;
                    Insides.YGInsides.CloseInterAdv();
                    return;
                }
            }
#endif
            if (!pause && nowAdsShow)
                return;

            bool wasPaused = isPauseGame;
            pauseGame = pause;

            if (pause)
                platformEffects = (editTimeScale, editAudioPause, editCursor, editEventSystem);

            UpdatePause(wasPaused);
        }

        // A modal owns its pause independently of browser focus and platform callbacks.
        public static void SetModalPause(bool pause)
        {
            if (modalPause == pause)
                return;

            bool wasPaused = isPauseGame;
            modalPause = pause;
            UpdatePause(wasPaused);
        }

        private static void UpdatePause(bool wasPaused)
        {
            bool paused = isPauseGame;
            if (paused && !wasPaused)
            {
                if (!resumeGameplayOnFocus)
                    GameplayStop(true);
                resumeGameplayOnFocus = false;
            }

            if (PauseGameYG.inst != null)
                PauseGameYG.inst.PauseDisabled();

            bool applyPlatformEffects = pauseGame && infoYG.Basic.autoPauseGame;
            if (modalPause || applyPlatformEffects)
            {
#if UNITY_EDITOR
                if (UnityEditor.EditorApplication.isPlaying &&
                    UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
#endif
                {
                    (bool timeScale, bool audio, bool cursor, bool eventSystem) effects =
                        applyPlatformEffects ? platformEffects : (false, false, false, false);
                    GameObject pauseObject = new GameObject("PauseGameYG");
                    pauseObject.AddComponent<PauseGameYG>().Setup(
                        effects.timeScale || modalPause, effects.audio,
                        effects.cursor || modalPause, effects.eventSystem);
                }
            }

            if (!paused && wasPaused)
            {
                resumeGameplayOnFocus = !isFocusWindowGame;
                if (!resumeGameplayOnFocus)
                    GameplayStart(true);
            }

            if (paused != wasPaused)
                onPauseGame?.Invoke(paused);
        }

        private static void ResumeGameplayAfterFocus()
        {
            if (!resumeGameplayOnFocus || isPauseGame)
                return;

            resumeGameplayOnFocus = false;
            GameplayStart(true);
        }

        public static void PauseGame(bool pause) => PauseGame(pause, infoYG.Basic.editTimeScale, true, true, infoYG.Basic.editEventSystem);
        public static void PauseGameNoEditEventSystem(bool pause) => PauseGame(pause, true, true, true, false);

    }
}

#if PLATFORM_WEBGL
namespace YG.Insides
{
    public partial class YGSendMessage
    {
        public void SetPauseGame(string pause) => YG2.PauseGame(pause == "true");
    }
}
#endif
