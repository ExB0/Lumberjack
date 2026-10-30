using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(SmoothCanvas))]
    public class Tasker : MonoBehaviour
    {
        [SerializeField] private LevelObjectivesView _view;

        public LevelObjectivesView View  => _view;
    }
}