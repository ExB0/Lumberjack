using UnityEngine;

namespace Room
{
    public class Item : MonoBehaviour
    {
        private void OnEnable()
        {
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
        }
    }
}
