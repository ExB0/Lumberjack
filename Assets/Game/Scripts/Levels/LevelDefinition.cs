using UnityEngine;

namespace Levels
{
    [CreateAssetMenu(menuName = "Game/Level/Level Definition")]
    public class LevelDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int _index = 1;
        [SerializeField] private string _sceneName;
        [SerializeField] private Sprite _preview;
        [SerializeField, Min(0)] private int _completionScore = 100;
        [SerializeField] private LevelObjectiveDefinition[] _objectives = System.Array.Empty<LevelObjectiveDefinition>();

        public int Index => 
            _index;

        public string SceneName => 
            _sceneName;

        public int CompletionScore => 
            Mathf.Max(0, _completionScore);

        public LevelObjectiveDefinition[] Objectives => 
            _objectives ?? System.Array.Empty<LevelObjectiveDefinition>();
    }
}