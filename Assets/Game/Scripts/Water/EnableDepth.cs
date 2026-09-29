using UnityEngine;

namespace Water
{
    [RequireComponent(typeof(Camera))]
    public class EnableDepth : MonoBehaviour
    {
        void OnEnable()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
        }
    }
}