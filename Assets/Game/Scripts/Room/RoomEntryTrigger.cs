using Player;
using UnityEngine;

namespace Room
{
    [RequireComponent(typeof(Collider))]
    public class RoomEntryTrigger : MonoBehaviour
    {
        [SerializeField] private RoomSearchManager _roomManager;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Harvester _))
            {
                _roomManager.gameObject.SetActive(true);

                _roomManager.StartSearch();

                gameObject.SetActive(false);
            }
        }
    }
}