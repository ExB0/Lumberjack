using Audio;
using DG.Tweening;
using UnityEngine;

namespace Room
{
    [RequireComponent(typeof(Voiceover))]
    public class FindableItem : MonoBehaviour
    {
        private const float InspectionCameraDistance = 2f;
        private const float InspectionScaleMultiplier = 1.5f;
        private const float InspectionTransitionDuration = 0.6f;
        private const float CollectionScaleMultiplier = 3f;
        private const float CollectionFlightDuration = 0.5f;
        private const float CollectionShrinkDuration = 0.1f;
        private const float InspectRotationSensitivity = 10f;

        private RoomSearchManager _manager;
        private Voiceover _voiceover;
        private Camera _roomCamera;
        private Vector3 _worldScale;
        private Collider _collider;
        private Rigidbody _rb;

        public enum ItemState
        {
            Idle,
            FlyingToCenter,
            Inspecting,
            FlyingAway,
        }

        public static FindableItem CurrentInspectedItem { get; private set; }

        public ItemState CurrentState { get; private set; } = ItemState.Idle;

        public void Setup(RoomSearchManager manager, Camera roomCamera)
        {
            _manager = manager;
            _roomCamera = roomCamera;
        }

        public void StartInspection()
        {
            if (CurrentState != ItemState.Idle)
            {
                return;
            }

            CurrentState = ItemState.FlyingToCenter;
            CurrentInspectedItem = this;

            transform.SetParent(null, true);

            if (_rb != null)
            {
                _rb.isKinematic = true;
            }

            if (_collider != null)
            {
                _collider.enabled = false;
            }

            if (_roomCamera == null)
            {
                return;
            }

            Vector3 centerScreenPos = _roomCamera.ViewportToWorldPoint(
                new Vector3(0.5f, 0.5f, InspectionCameraDistance));

            Quaternion lookAtCamera = Quaternion.LookRotation(centerScreenPos - _roomCamera.transform.position);

            if (_voiceover != null)
            {
                _voiceover.Play();
            }

            Sequence seq = DOTween.Sequence();
            seq.Join(transform.DOMove(centerScreenPos, InspectionTransitionDuration).SetEase(Ease.OutBack));
            seq.Join(transform.DOScale(_worldScale * InspectionScaleMultiplier, InspectionTransitionDuration));
            seq.Join(transform.DORotateQuaternion(lookAtCamera, InspectionTransitionDuration));

            seq.OnComplete(() =>
            {
                CurrentState = ItemState.Inspecting;
                if (_collider != null)
                {
                    _collider.enabled = true;
                }
            });
        }

        public void FlyAwayAndDestroy()
        {
            if (CurrentState != ItemState.Inspecting)
            {
                return;
            }

            CurrentState = ItemState.FlyingAway;
            if (_collider != null)
            {
                _collider.enabled = false;
            }

            Vector3 flyToCameraPos = _roomCamera.transform.position;

            Sequence seq = DOTween.Sequence();

            seq.Append(transform.DOMove(flyToCameraPos, CollectionFlightDuration).SetEase(Ease.InQuad));
            seq.Join(transform.DOScale(_worldScale * CollectionScaleMultiplier, CollectionFlightDuration));

            seq.Append(transform.DOScale(Vector3.zero, CollectionShrinkDuration));

            seq.OnComplete(() =>
            {
                CurrentInspectedItem = null;
                _manager.OnItemDestroyed(this);
                Destroy(gameObject);
            });
        }

        private void Awake()
        {
            _voiceover = GetComponent<Voiceover>();
            _collider = GetComponent<Collider>();
            _rb = GetComponent<Rigidbody>();

            _worldScale = transform.lossyScale;
        }

        private void Update()
        {
            if (CurrentState == ItemState.Inspecting)
            {
                float mouseX = Input.GetAxis("Mouse X");
                float mouseY = Input.GetAxis("Mouse Y");

                transform.Rotate(_roomCamera.transform.up, -mouseX * InspectRotationSensitivity, Space.World);
                transform.Rotate(_roomCamera.transform.right, mouseY * InspectRotationSensitivity, Space.World);
            }
        }
    }
}