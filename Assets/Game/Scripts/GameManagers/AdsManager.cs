using System;
using System.Collections;
using UnityEngine;
using YG;
using YG.Insides;

namespace GameManagers
{
    public sealed class AdsManager : MonoBehaviour
    {
        private const int ActionsBeforeAd = 3;
        private const float AdCooldownSeconds = 60f;
        private const float AdCallbackTimeoutSeconds = 5f;

        private int _actionsSinceAd;
        private float _nextAdTime;
        private float _adCallbackDeadline;
        private bool _adClosed;
        private bool _adFailed;

        private void OnEnable()
        {
            YG2.onCloseInterAdv += OnAdClosed;
            YG2.onErrorInterAdv += OnAdError;
        }

        private void OnDisable()
        {
            YG2.onCloseInterAdv -= OnAdClosed;
            YG2.onErrorInterAdv -= OnAdError;
            StopAllCoroutines();
            YG2.SetModalPause(this, false);
        }

        public void RunAfterInterstitial(Action continueTransition)
        {
            _actionsSinceAd = Mathf.Min(_actionsSinceAd + 1, ActionsBeforeAd);
            float now = Time.realtimeSinceStartup;

            if (_actionsSinceAd < ActionsBeforeAd || now < _nextAdTime || !CanRequestAd())
            {
                continueTransition();
                return;
            }

            _actionsSinceAd = 0;
            _nextAdTime = now + AdCooldownSeconds;
            StartCoroutine(WaitForInterstitial(continueTransition));
        }

        private static bool CanRequestAd()
        {
#if UNITY_EDITOR
            return YG2.isSDKEnabled && YG2.infoYG.Simulation.enableInterAdv && YG2.isTimerAdvCompleted;
#elif UNITY_WEBGL && YandexGamesPlatform_yg
            return YG2.isSDKEnabled && YG2.isTimerAdvCompleted;
#else
            return false;
#endif
        }

        private IEnumerator WaitForInterstitial(Action continueTransition)
        {
            _adClosed = false;
            _adFailed = false;
            _adCallbackDeadline = Time.realtimeSinceStartup + AdCallbackTimeoutSeconds;
            YG2.SetModalPause(this, true);
            YG2.InterstitialAdvShow();

            while (!_adClosed && ((YG2.nowInterAdv && !_adFailed) ||
                   Time.realtimeSinceStartup < _adCallbackDeadline))
            {
                yield return null;
            }

            // An SDK error can leave the flag set if the ad had already opened.
            if (_adFailed && YG2.nowInterAdv)
            {
                YGInsides.CloseInterAdv(false);
            }

            YG2.SetModalPause(this, false);
            continueTransition();
        }

        private void OnAdClosed() => _adClosed = true;

        private void OnAdError()
        {
            _adFailed = true;
            _adCallbackDeadline = Time.realtimeSinceStartup + AdCallbackTimeoutSeconds;
        }
    }
}
