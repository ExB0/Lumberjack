using UnityEngine;
using DG.Tweening;
using Audio;

namespace Room
{
    [RequireComponent(typeof(Voiceover))]
    public class FindableItem : MonoBehaviour
    {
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
            FlyingAway
        }

        public ItemState CurrentState { get; private set; } = ItemState.Idle;
        public static FindableItem CurrentInspectedItem { get; private set; }

        private void Awake()
        {
            _voiceover = GetComponent<Voiceover>();
            _collider = GetComponent<Collider>();
            _rb = GetComponent<Rigidbody>();

            _worldScale = transform.lossyScale;
        }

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

            Vector3 centerScreenPos = _roomCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 2f));

            Quaternion lookAtCamera = Quaternion.LookRotation(centerScreenPos - _roomCamera.transform.position);

            if (_voiceover != null)
            {
                _voiceover.Play();
            }

            Sequence seq = DOTween.Sequence();
            seq.Join(transform.DOMove(centerScreenPos, 0.6f).SetEase(Ease.OutBack));
            seq.Join(transform.DOScale(_worldScale * 1.5f, 0.6f));
            seq.Join(transform.DORotateQuaternion(lookAtCamera, 0.6f));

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

            seq.Append(transform.DOMove(flyToCameraPos, 0.5f).SetEase(Ease.InQuad));
            seq.Join(transform.DOScale(_worldScale * 3f, 0.5f));

            seq.Append(transform.DOScale(Vector3.zero, 0.1f));

            seq.OnComplete(() =>
            {
                CurrentInspectedItem = null;
                _manager.OnItemDestroyed(this);
                Destroy(gameObject);
            });
        }

        private void Update()
        {
            if (CurrentState == ItemState.Inspecting)
            {
                float mouseX = Input.GetAxis("Mouse X");
                float mouseY = Input.GetAxis("Mouse Y");

                transform.Rotate(_roomCamera.transform.up, -mouseX * 10f, Space.World);
                transform.Rotate(_roomCamera.transform.right, mouseY * 10f, Space.World);
            }
        }
    }
}
