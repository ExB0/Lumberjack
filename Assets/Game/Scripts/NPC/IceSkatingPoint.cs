using UnityEngine;

namespace NPC
{
    public class IceSkatingPoint : MonoBehaviour
    {
        private const float SkatingPointGizmoRadius = 0.5f;

        public bool IsOccupied { get; private set; } = false;

        public bool TryReserve()
        {
            if (IsOccupied)
            {
                return false;
            }

            IsOccupied = true;
            return true;
        }

        public void Release()
        {
            IsOccupied = false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsOccupied ? Color.red : Color.green;
            Gizmos.DrawSphere(transform.position, SkatingPointGizmoRadius);
        }
    }
}
