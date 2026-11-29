using UnityEngine;

namespace Visuals
{
    [RequireComponent(typeof(MeshRenderer))]
    public class RendererToggler : MonoBehaviour
    {
        private MeshRenderer _meshRenderer;

        private void Awake()
        {
            _meshRenderer = GetComponent<MeshRenderer>();
        }
    }
}