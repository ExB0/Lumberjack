using UnityEngine;

namespace Buildings
{
    public class ParentInstaller : MonoBehaviour
    {
        [SerializeField] private Transform _parent;

        public Transform Parent => 
            _parent;
    }
}