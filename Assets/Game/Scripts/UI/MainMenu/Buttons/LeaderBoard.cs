using Leaderboards;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class LeaderBoard : MenuButton
    {
        [SerializeField] private LevelLeaderboardSync _levelLeaderboardSync;

        private SmoothCanvas _smoothCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_levelLeaderboardSync == null)
            {
                Debug.LogError($"[{name}] LevelLeaderboardSync не назначен!", this);
                return;
            }

            if (!_levelLeaderboardSync.TryGetComponent(out _smoothCanvas))
                Debug.LogError($"[{name}] На LevelLeaderboardSync нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            if (_smoothCanvas == null)
            {
                Debug.LogError($"[{name}] _smoothCanvas == null", this);
                return;
            }

            _smoothCanvas.ShowImmediate();
        }
    }
}