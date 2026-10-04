using LeaderBoard;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class LeaderBoard : MenuButton
    {
        [SerializeField] private LevelLeaderboardSync _levelLeaderboardSync;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_levelLeaderboardSync == null)
            {
                Debug.LogError($"[{name}] LevelLeaderboardSync не назначен!", this);
                return;
            }

            if (!_levelLeaderboardSync.TryGetComponent(out _targetCanvas))
                Debug.LogError($"[{name}] На LevelLeaderboardSync нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}