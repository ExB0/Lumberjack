using UnityEngine;

namespace Paths
{
    public class Segment : MonoBehaviour
    {
        private const int RectangleSideCount = 4;
        private const int MaxRejectionAttempts = 32;

        [Header("Область спавна частиц (прямоугольник)")]
        [Tooltip("Смещение центра области относительно сегмента (локально)")]
        [SerializeField] private Vector3 _spawnOffset = Vector3.zero;

        [Tooltip("Внешний размер прямоугольника: X = ширина, Y = длина (по осям X и Z)")]
        [SerializeField] private Vector2 _outerSize = new(3f, 3f);

        [Tooltip("Внутренний размер прямоугольника: X = ширина, Y = длина. Ближе частицы не спавнятся")]
        [SerializeField] private Vector2 _innerSize = new(1f, 1f);

        [Tooltip("Разброс по высоте (Y)")]
        [SerializeField, Min(0f)] private float _heightScatter = 0.2f;

        private enum RectSide
        {
            Top = 0,
            Bottom = 1,
            Right = 2,
            Left = 3,
        }

        public Vector3 GetParticleSpawnPoint()
        {
            Vector2 point = GetRandomPointInRectRing(_innerSize, _outerSize);

            Vector3 localOffset = new(
                point.x,
                GetRandomHeight(),
                point.y);

            return transform.TransformPoint(_spawnOffset + localOffset);
        }

        private Vector2 GetRandomPointInRectRing(Vector2 inner, Vector2 outer)
        {
            Vector2 innerHalf = ClampInnerToOuter(inner, outer) * 0.5f;
            Vector2 outerHalf = outer * 0.5f;

            for (int i = 0; i < MaxRejectionAttempts; i++)
            {
                Vector2 point = GetRandomPointInRect(outerHalf);

                if (IsOutsideInnerRect(point, innerHalf))
                {
                    return point;
                }
            }

            return GetRandomPointOnRectBorder(outerHalf);
        }

        private float GetRandomHeight()
        {
            return Random.Range(-_heightScatter, _heightScatter);
        }

        private static Vector2 GetRandomPointInRect(Vector2 halfSize)
        {
            return new Vector2(
                Random.Range(-halfSize.x, halfSize.x),
                Random.Range(-halfSize.y, halfSize.y));
        }

        private static bool IsOutsideInnerRect(Vector2 point, Vector2 innerHalf)
        {
            return Mathf.Abs(point.x) >= innerHalf.x || Mathf.Abs(point.y) >= innerHalf.y;
        }

        private static Vector2 GetRandomPointOnRectBorder(Vector2 halfSize)
        {
            RectSide side = GetRandomRectSide();
            float tX = Random.Range(-halfSize.x, halfSize.x);
            float tY = Random.Range(-halfSize.y, halfSize.y);

            switch (side)
            {
                case RectSide.Top:
                    return new Vector2(tX, halfSize.y);

                case RectSide.Bottom:
                    return new Vector2(tX, -halfSize.y);

                case RectSide.Right:
                    return new Vector2(halfSize.x, tY);

                default:
                    return new Vector2(-halfSize.x, tY);
            }
        }

        private static RectSide GetRandomRectSide()
        {
            return (RectSide)Random.Range(0, RectangleSideCount);
        }

        private static Vector2 ClampInnerToOuter(Vector2 inner, Vector2 outer)
        {
            return new Vector2(
                Mathf.Min(inner.x, outer.x),
                Mathf.Min(inner.y, outer.y));
        }
    }
}