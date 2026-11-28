using UnityEngine;

namespace Water
{
    [RequireComponent(typeof(Camera))]
    public class EnableDepth : MonoBehaviour
    {
        private void OnEnable()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
        }
    }
}