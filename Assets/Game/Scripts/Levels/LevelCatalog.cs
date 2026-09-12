using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Levels
{
    [CreateAssetMenu(menuName = "Game/Level/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<LevelDefinition> _levels;

        public IReadOnlyList<LevelDefinition> Levels => _levels;

        public LevelDefinition GetByIndex(int index)
        {
            return _levels.FirstOrDefault(l => l.Index == index);
        }

        public LevelDefinition First => _levels.OrderBy(l => l.Index).FirstOrDefault();
    }
}