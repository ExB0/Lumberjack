using UnityEngine;

namespace Interfaces
{
    public interface IPresentationElement
    {
        bool IsActive { get; }

        Vector2 AnchoredPosition { get; }

        void SetAlpha(float alpha);

        void SetScale(float scale);

        void SetPosition(Vector2 anchoredPosition);

        void SetRotation(float zDegrees);

        void SetActive(bool active);
    }
}