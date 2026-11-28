using System.Collections;
using UnityEngine;

namespace Movement
{
    public class WaypointWalker : MonoBehaviour
    {
        private const float CameraDirectionThresholdSquared = 0.01f;
        private const float WaypointGizmoRadius = 0.5f;

        [Header("Настройки маршрута")]
        [Tooltip("Массив точек. ПОСЛЕДНЯЯ точка используется только для события с пожаром!")]
        [SerializeField] private Transform[] _waypoints;

        [Tooltip("Зациклить маршрут?")]
        [SerializeField] private bool _loop = true;

        [Tooltip("Задержка в секундах в каждой точке")]
        [SerializeField] private float _waitTimeAtPoint = 2f;

        [Header("Взаимодействие с камерой")]
        [SerializeField] private bool _lookAtCameraOnStop = true;
        [SerializeField] private Transform _cameraTransform;

        [Header("Анимация")]
        [SerializeField] private Animator _animator;
        [Tooltip("Имя параметра (Bool) для анимации разговора")]
        [SerializeField] private string _talkAnimParam = "isPlayTalk";

        private CharacterMover _mover;
        private Coroutine _patrolCoroutine;

        private WaitForSeconds _waitTimeAtPointWait;

        private void Awake()
        {
            _waitTimeAtPointWait = new WaitForSeconds(_waitTimeAtPoint);

            _mover = GetComponent<CharacterMover>();
            if (_animator == null) _animator = GetComponent<Animator>();

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (_waypoints.Length > 1 && _mover != null)
            {
                StartPatrol();
            }
        }

        private void OnEnable()
        {
            //if (_waypoints.Length > 1 && _mover != null)
            //{
            //    StartPatrol();
            //}

            StartPatrol();
        }

        public void StartPatrol(int startIndex = 0)
        {
            if (_patrolCoroutine != null)
            {
                StopCoroutine(_patrolCoroutine);
            }

            _patrolCoroutine = StartCoroutine(PatrolRoutine(startIndex));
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

        public void GoToLastPointAndTalk()
        {
            if (_waypoints.Length == 0)
            {
                return;
            }

            StopPatrol();
            StartCoroutine(GoToLastPointRoutine());
        }

        public void ReturnToPatrol()
        {
            StopAllCoroutines();

            if (_animator != null)
            {
                _animator.SetBool(_talkAnimParam, false);
            }

            int closestIndex = 0;
            float minDistance = float.MaxValue;
            int patrolLength = _waypoints.Length - 1;

            for (int i = 0; i < patrolLength; i++)
            {
                float dist = Vector3.Distance(transform.position, _waypoints[i].position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    closestIndex = i;
                }
            }

            StartPatrol(closestIndex);
        }

        private IEnumerator GoToLastPointRoutine()
        {
            Transform lastPoint = _waypoints[_waypoints.Length - 1];

            yield return _mover.MoveTo(lastPoint.position);

            if (_lookAtCameraOnStop && _cameraTransform != null)
            {
                Vector3 directionToCamera = _cameraTransform.position - transform.position;
                directionToCamera.y = 0;
                if (directionToCamera.sqrMagnitude > CameraDirectionThresholdSquared)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(directionToCamera);
                    yield return _mover.RotateTo(lookRotation);
                }
            }

            if (_animator != null)
            {
                _animator.SetBool(_talkAnimParam, true);
            }

            while (true)
            {
                yield return null;
            }
        }

        private IEnumerator PatrolRoutine(int startIndex)
        {
            int currentIndex = startIndex;
            int patrolLength = _waypoints.Length - 1;

            if (patrolLength <= 0)
            {
                yield break;
            }

            while (true)
            {
                Transform targetPoint = _waypoints[currentIndex];

                yield return _mover.MoveTo(targetPoint.position);

                if (_lookAtCameraOnStop && _cameraTransform != null)
                {
                    Vector3 directionToCamera = _cameraTransform.position - transform.position;
                    directionToCamera.y = 0;
                    if (directionToCamera.sqrMagnitude > CameraDirectionThresholdSquared)
                    {
                        Quaternion lookRotation = Quaternion.LookRotation(directionToCamera);
                        yield return _mover.RotateTo(lookRotation);
                    }
                }

                if (_waitTimeAtPoint > 0)
                {
                    yield return _waitTimeAtPointWait;
                }

                currentIndex++;

                if (currentIndex >= patrolLength)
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
            if (_waypoints == null || _waypoints.Length == 0)
            {
                return;
            }

            for (int i = 0; i < _waypoints.Length; i++)
            {
                if (_waypoints[i] == null)
                {
                    continue;
                }

                Gizmos.color = (i == _waypoints.Length - 1) ? Color.red : Color.green;
                Gizmos.DrawWireSphere(_waypoints[i].position, WaypointGizmoRadius);

                if (i < _waypoints.Length - 1)
                {
                    int nextIndex = (i + 1) % (_waypoints.Length - 1);
                    if (_waypoints[nextIndex] != null && i != _waypoints.Length - 2)
                    {
                        Gizmos.DrawLine(_waypoints[i].position, _waypoints[nextIndex].position);
                    }
                }
            }
        }
    }
}