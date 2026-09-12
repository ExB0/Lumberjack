using UnityEngine;

namespace Levels
{
    [CreateAssetMenu(menuName = "Game/Level/Level Definition")]
    public class LevelDefinition : ScriptableObject
    {
        [SerializeField] private int _index;       // номер уровня, показывается на кнопке (1, 2, 3...)
        [SerializeField] private string _sceneName; // имя сцены — задаётся вручную в инспекторе
        [SerializeField] private Sprite _preview;   // картинка уровня (необязательно)

        public int Index => _index;
        public string SceneName => _sceneName;
        public Sprite Preview => _preview;
    }
}