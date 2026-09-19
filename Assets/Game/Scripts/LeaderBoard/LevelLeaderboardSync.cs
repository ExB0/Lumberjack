using System;

using UnityEngine;

using Levels;

using YG;
using YG.Utils.LB;

namespace Leaderboards
{
    public class LevelLeaderboardSync : MonoBehaviour
    {
        [SerializeField] private string _leaderboardName = "LeaderboardScores";
        [SerializeField, Min(5f)] private float _retrySeconds = 30f;

        private static LevelLeaderboardSync _instance;

        private bool _needsSync = true;
        private bool _waiting;

        private float _nextAttemptTime;
        private float _responseDeadline;

        private string _playerId;
        private string _requestPlayerId;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;

            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            if (_instance != this)
                return;

            LevelProgressService.ProgressChanged += RequestSync;
            YG2.onGetLeaderboard += OnLeaderboardReceived;

            RequestSync();
        }

        private void OnDisable()
        {
            LevelProgressService.ProgressChanged -= RequestSync;
            YG2.onGetLeaderboard -= OnLeaderboardReceived;

            _waiting = false;
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
                RequestSync();
        }

        private void Update()
        {
            if (_instance != this ||
                string.IsNullOrWhiteSpace(_leaderboardName))
            {
                return;
            }

            if (!YG2.isSDKEnabled || !YG2.player.auth)
            {
                _playerId = null;
                _waiting = false;
                _needsSync = true;

                return;
            }

            if (_playerId != YG2.player.id)
            {
                _playerId = YG2.player.id;
                _waiting = false;
                _needsSync = true;
            }

            float now = Time.unscaledTime;

            if (_waiting)
            {
                if (now >= _responseDeadline)
                    RetryLater();

                return;
            }

            if (!_needsSync || now < _nextAttemptTime)
                return;

            if (LevelProgressService.GetTotalScore() <= 0)
            {
                _needsSync = false;
                return;
            }

            _waiting = true;
            _needsSync = false;

            _requestPlayerId = _playerId;
            _responseDeadline = now + 10f;
            _nextAttemptTime = now + 2f;

            try
            {
                YG2.GetLeaderboard(_leaderboardName, 1, 1);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Ошибка чтения лидерборда: {exception.Message}");

                RetryLater();
            }
        }

        public void RequestSync()
        {
            _needsSync = true;
        }

        private void OnLeaderboardReceived(LBData data)
        {
            if (!_waiting ||
                data == null ||
                data.technoName != _leaderboardName)
            {
                return;
            }

            if (!YG2.isSDKEnabled ||
                !YG2.player.auth ||
                YG2.player.id != _requestPlayerId)
            {
                RetryLater();
                return;
            }

            _waiting = false;
            
            if (string.IsNullOrEmpty(data.type))
            {
                RetryLater();
                return;
            }

            int serverScore = data.currentPlayer != null
                ? data.currentPlayer.score
                : 0;

            int totalScore = LevelProgressService.GetTotalScore();

            if (serverScore >= totalScore)
            {
                _needsSync = false;
                return;
            }

            try
            {
                YG2.SetLeaderboard(_leaderboardName, totalScore);
                
                RetryLater();
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Ошибка отправки очков: {exception.Message}");

                RetryLater();
            }
        }

        private void RetryLater()
        {
            _waiting = false;
            _needsSync = true;

            _nextAttemptTime = Time.unscaledTime +
                               Mathf.Max(5f, _retrySeconds);
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }
    }
}