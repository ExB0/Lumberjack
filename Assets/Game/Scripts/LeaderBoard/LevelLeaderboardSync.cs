using System;
using UnityEngine;
using YG;
using YG.Utils.LB;
using Levels;

namespace LeaderBoard
{
    public class LevelLeaderboardSync : MonoBehaviour
    {
        private const float MinimumRetryDelay = 5f;
        private const float ResponseTimeout = 10f;
        private const float MinimumRequestInterval = 2f;
        private const int LeaderboardTopPlayers = 1;
        private const int LeaderboardAroundPlayer = 1;

        [SerializeField] private string _leaderboardName = "LeaderboardScores";
        [SerializeField, Min(MinimumRetryDelay)] private float _retryDelay = 30f;

        private bool _isSyncRequired = true;
        private bool _isWaitingForResponse;

        private float _nextAttemptTime;
        private float _responseDeadline;

        private string _playerId;
        private string _requestPlayerId;

        private void OnEnable()
        {
            LevelProgressService.ProgressChanged += OnProgressChanged;
            YG2.onGetLeaderboard += OnLeaderboardReceived;

            MarkSyncRequired();
        }

        private void OnDisable()
        {
            LevelProgressService.ProgressChanged -= OnProgressChanged;
            YG2.onGetLeaderboard -= OnLeaderboardReceived;

            _isWaitingForResponse = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                return;
            }

            MarkSyncRequired();
        }

        private void Update()
        {
            if (string.IsNullOrWhiteSpace(_leaderboardName))
            {
                return;
            }

            if (!YG2.isSDKEnabled || !YG2.player.auth)
            {
                ResetPlayerState();
                return;
            }

            UpdatePlayerState();

            if (_isWaitingForResponse)
            {
                CheckResponseTimeout();
                return;
            }

            if (!_isSyncRequired ||
                Time.unscaledTime < _nextAttemptTime)
            {
                return;
            }

            int totalScore =
                LevelProgressService.GetTotalScore();

            if (totalScore <= 0)
            {
                _isSyncRequired = false;
                return;
            }

            RequestLeaderboard();
        }

        private void MarkSyncRequired()
        {
            _isSyncRequired = true;
        }

        private void ResetPlayerState()
        {
            _playerId = null;
            _requestPlayerId = null;

            _isWaitingForResponse = false;
            _isSyncRequired = true;
        }

        private void UpdatePlayerState()
        {
            if (_playerId == YG2.player.id)
            {
                return;
            }

            _playerId = YG2.player.id;
            
            _isWaitingForResponse = false;
            _isSyncRequired = true;
        }

        private void CheckResponseTimeout()
        {
            if (Time.unscaledTime < _responseDeadline)
            {
                return;
            }

            ScheduleRetry();
        }

        private void RequestLeaderboard()
        {
            _isWaitingForResponse = true;
            _isSyncRequired = false;

            _requestPlayerId = _playerId;

            float currentTime =
                Time.unscaledTime;

            _responseDeadline =
                currentTime + ResponseTimeout;

            _nextAttemptTime =
                currentTime + MinimumRequestInterval;

            try
            {
                YG2.GetLeaderboard(
                    _leaderboardName,
                    LeaderboardTopPlayers,
                    LeaderboardAroundPlayer);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"LevelLeaderboardSync: failed to read leaderboard. {exception.Message}",
                    this);

                ScheduleRetry();
            }
        }

        private void SendScore(int score)
        {
            try
            {
                YG2.SetLeaderboard(
                    _leaderboardName,
                    score);

                ScheduleRetry();
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"LevelLeaderboardSync: failed to send score. {exception.Message}",
                    this);

                ScheduleRetry();
            }
        }

        private void ScheduleRetry()
        {
            _isWaitingForResponse = false;
            _isSyncRequired = true;

            _nextAttemptTime =
                Time.unscaledTime +
                Mathf.Max(
                    MinimumRetryDelay,
                    _retryDelay);
        }

        private void OnProgressChanged()
        {
            MarkSyncRequired();
        }

        private void OnLeaderboardReceived(LBData data)
        {
            if (!_isWaitingForResponse ||
                data == null ||
                data.technoName != _leaderboardName)
            {
                return;
            }

            if (!YG2.isSDKEnabled ||
                !YG2.player.auth ||
                YG2.player.id != _requestPlayerId)
            {
                ScheduleRetry();
                return;
            }

            _isWaitingForResponse = false;

            if (string.IsNullOrEmpty(data.type))
            {
                ScheduleRetry();
                return;
            }

            int serverScore =
                data.currentPlayer != null
                    ? data.currentPlayer.score
                    : 0;

            int localScore =
                LevelProgressService.GetTotalScore();

            if (serverScore >= localScore)
            {
                _isSyncRequired = false;
                return;
            }

            SendScore(localScore);
        }
    }
}