using Levels;

using SaveSystem;
using UnityEngine;
using YG;

#if UNITY_WEBGL && !UNITY_EDITOR && YandexGamesPlatform_yg
using System.Runtime.InteropServices;
#endif

namespace LeaderBoard
{
    public class LevelLeaderboardSync : MonoBehaviour
    {
        private const float MinimumRetryDelay = 5f;

        [SerializeField] private string _leaderboardName = "LeaderboardScores";
        [SerializeField]
        [Min(MinimumRetryDelay)]
        private float _retryDelay = 30f;

        private bool HasLeaderboardName => !string.IsNullOrWhiteSpace(_leaderboardName);

        private float RetryDelay => Mathf.Max(MinimumRetryDelay, _retryDelay);

#if UNITY_WEBGL && !UNITY_EDITOR && YandexGamesPlatform_yg
        private const float ResponseTimeout = 10f;
        private const float MinimumRequestInterval = 2f;

        private static int s_nextRequestId;
        private string _playerId;
        private int _confirmedScore;
        private int _pendingRequest;
        private int _pendingScore;
        private float _responseDeadline;
        private float _nextAttemptTime;

        [DllImport("__Internal")]
        private static extern void SyncLeaderboardScore_js(string name, int score, string playerId, int requestId);

        private void OnEnable() => YG2.onLeaderboardScoreSynced += OnScoreSynced;

        private void OnDisable()
        {
            YG2.onLeaderboardScoreSynced -= OnScoreSynced;
            _pendingRequest = 0;
        }

        private void Update()
        {
            if (!YG2.isSDKEnabled || SaveManager.Instance == null ||
                !YG2.infoYG.Leaderboards.enable || !HasLeaderboardName)
            {
                return;
            }

            string playerId = YG2.player.auth ? YG2.player.id : null;
            if (_playerId != playerId)
            {
                _playerId = playerId;
                _confirmedScore = 0;
                _pendingRequest = 0;
                _nextAttemptTime = Time.unscaledTime;
            }

            if (string.IsNullOrEmpty(_playerId))
            {
                return;
            }

            float now = Time.unscaledTime;
            if (_pendingRequest != 0)
            {
                if (now >= _responseDeadline)
                {
                    Retry();
                }
                return;
            }

            if (now < _nextAttemptTime)
            {
                return;
            }

            _nextAttemptTime = now + MinimumRequestInterval;
            int score = LevelProgressService.GetTotalScore();
            if (score <= _confirmedScore)
            {
                return;
            }

            _pendingRequest = ++s_nextRequestId;
            _pendingScore = score;
            _responseDeadline = now + ResponseTimeout;
            SyncLeaderboardScore_js(_leaderboardName, score, _playerId, _pendingRequest);
        }

        private void OnScoreSynced(string name, int requestId, bool success, bool updated)
        {
            if (name != _leaderboardName || requestId != _pendingRequest ||
                !YG2.player.auth || YG2.player.id != _playerId)
            {
                return;
            }

            if (!success)
            {
                Retry();
                return;
            }

            _confirmedScore = _pendingScore;
            _pendingRequest = 0;
        }

        private void Retry()
        {
            _pendingRequest = 0;
            _nextAttemptTime = Time.unscaledTime + RetryDelay;
        }
#endif
    }
}