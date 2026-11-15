using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Movement
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class CharacterWalker : MonoBehaviour
    {
        private const string IsWalking = nameof(IsWalking);

        [Header("Настройки анимации")]
        [SerializeField] private string _walkStateName = "HumanF@Walk01_Forward";
        [SerializeField] private string _idleStateName = "HumanM@Idle01";

        [SerializeField] private Transform _target;

        private Animator _animator;
        private NavMeshAgent _agent;
        private bool _isWalking = false;
        private Vector3 _startPosition;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _agent = GetComponent<NavMeshAgent>();

            SpawnOnNavMesh();
            _startPosition = transform.position;
        }

        private IEnumerator Start()
        {
            StartWalking(_target.position);
            yield return new WaitForSeconds(5);
            ReturnToStartPosition();
        }

        private void Update()
        {
            if (!_isWalking) return;

            // Добавлена погрешность 0.1f. Агент может остановиться чуть раньше цели,
            // и remainingDistance будет чуть больше stoppingDistance.
            if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
            {
                StopWalking();
            }
        }

        public void StartWalking(Vector3 targetPosition)
        {
            // Если агент не на сетке, принудительно возвращаем его
            if (!_agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    _agent.Warp(hit.position);
                else
                    return; // Если рядом нет сетки, отменяем движение
            }

            _isWalking = true;
            _agent.isStopped = false; // Возобновляем движение, если агент был остановлен
            _agent.SetDestination(targetPosition);
            _animator.CrossFade(_walkStateName, 0.2f);
        }

        public void StopWalking()
        {
            if (!_isWalking) return; // Защита от повторного вызова

            _isWalking = false;
            _agent.isStopped = true; // Принудительно останавливаем агента
            _agent.ResetPath();
            _animator.CrossFade(_idleStateName, 0.2f);
            Debug.Log("Персонаж остановился.");
        }

        public void ReturnToStartPosition()
        {
            Debug.Log("Возврат в стартовую позицию.");
            // Убрали принудительный сброс _isWalking = false, 
            // так как StartWalking сам установит его в true
            StartWalking(_startPosition);
        }

        private void SpawnOnNavMesh()
        {
            _agent.enabled = false;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }

            _agent.enabled = true;
        }
    }
}