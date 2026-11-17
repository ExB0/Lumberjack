using System.Collections;
using UnityEngine;

namespace Movement
{
    public class WaypointWalker : MonoBehaviour
    {
        [Header("Настройки маршрута")]
        [Tooltip("Массив точек, по которым будет ходить персонаж")]
        [SerializeField] private Transform[] _waypoints;

        [Tooltip("Зациклить маршрут? (если выключено, персонаж пройдет маршрут 1 раз)")]
        [SerializeField] private bool _loop = true;

        [Tooltip("Задержка в секундах в каждой точке")]
        [SerializeField] private float _waitTimeAtPoint = 2f;

        [Header("Взаимодействие с камерой")]
        [Tooltip("Смотреть на камеру при остановке на точке?")]
        [SerializeField] private bool _lookAtCameraOnStop = true;

        [Tooltip("Ссылка на камеру. Если пусто, скрипт попытается найти главную камеру (Main Camera)")]
        [SerializeField] private Transform _cameraTransform;

        private CharacterMover _mover;
        private Coroutine _patrolCoroutine;

        private void Awake()
        {
            _mover = GetComponent<CharacterMover>();

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (_waypoints.Length > 0 && _mover != null)
            {
                StartPatrol();
            }
        }

        public void StartPatrol()
        {
            if (_patrolCoroutine != null)
                StopCoroutine(_patrolCoroutine);

            _patrolCoroutine = StartCoroutine(PatrolRoutine());
        }

        public void StopPatrol()
        {
            if (_patrolCoroutine != null)
            {
                StopCoroutine(_patrolCoroutine);
                _patrolCoroutine = null;
                _mover.StopMovement();
            }
        }

        private IEnumerator PatrolRoutine()
        {
            int currentIndex = 0;

            while (true)
            {
                Transform targetPoint = _waypoints[currentIndex];

                yield return _mover.MoveTo(targetPoint.position);

                if (_lookAtCameraOnStop && _cameraTransform != null)
                {
                    Vector3 directionToCamera = _cameraTransform.position - transform.position;

                    directionToCamera.y = 0;

                    if (directionToCamera.sqrMagnitude > 0.01f)
                    {
                        Quaternion lookRotation = Quaternion.LookRotation(directionToCamera);

                        yield return _mover.RotateTo(lookRotation);
                    }
                }

                if (_waitTimeAtPoint > 0)
                {
                    yield return new WaitForSeconds(_waitTimeAtPoint);
                }

                currentIndex++;

                if (currentIndex >= _waypoints.Length)
                {
                    if (_loop)
                    {
                        currentIndex = 0;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            _patrolCoroutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (_waypoints == null || _waypoints.Length < 2) return;

            Gizmos.color = Color.green;
            for (int i = 0; i < _waypoints.Length; i++)
            {
                if (_waypoints[i] == null) continue;

                Gizmos.DrawWireSphere(_waypoints[i].position, 0.5f);

                int nextIndex = (i + 1) % _waypoints.Length;
                if (_waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(_waypoints[i].position, _waypoints[nextIndex].position);
                }
            }
        }
    }
}