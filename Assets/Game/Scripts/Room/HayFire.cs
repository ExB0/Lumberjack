using System.Collections;
using UnityEngine;
using Levels;
using Movement;

namespace Room
{
    public class HayFire : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Ссылка на скрипт точки (LevelObjectiveTarget)")]
        [SerializeField] private LevelObjectiveTarget _objectiveTarget;

        [Tooltip("Объект с нормальным сеном (родитель Hay)")]
        [SerializeField] private GameObject _normalHay;

        [Tooltip("Объект со сгоревшим сеном (Burnt Hay)")]
        [SerializeField] private GameObject _burntHay;

        [SerializeField] private WaypointWalker _npcWalker;

        [Header("Settings")]
        [Tooltip("Сколько секунд горит сено перед тем, как превратиться в пепел")]
        [SerializeField] private float _burnDuration = 3f;

        private ParticleSystem[] _fireParticles;
        private Coroutine _burnCoroutine;
        private WaitForSeconds _burnDurationWait;

        private void Awake()
        {
            _burnDurationWait = new WaitForSeconds(_burnDuration);

            if (_normalHay != null)
            {
                _fireParticles = _normalHay.GetComponentsInChildren<ParticleSystem>(true);
            }
        }

        private void Start()
        {
            SetNormalState();
        }

        private void OnEnable()
        {
            if (_objectiveTarget != null)
            {
                _objectiveTarget.Reached += OnTargetReached;
            }
        }

        private void OnDisable()
        {
            if (_objectiveTarget != null)
            {
                _objectiveTarget.Reached -= OnTargetReached;
            }
        }

        [ContextMenu("Reset Hay (For Testing)")]
        public void ResetHay()
        {
            if (_burnCoroutine != null)
            {
                StopCoroutine(_burnCoroutine);
                _burnCoroutine = null;
            }

            SetNormalState();

            if (_objectiveTarget != null && !_objectiveTarget.gameObject.activeSelf)
            {
                _objectiveTarget.gameObject.SetActive(true);
            }

            Debug.Log("<color=green>Сено успешно сброшено для тестирования!</color>");
        }

        private IEnumerator BurnRoutine()
        {
            if (_fireParticles != null)
            {
                foreach (var ps in _fireParticles)
                {
                    ps.gameObject.SetActive(true);
                    ps.Play();
                }
            }

            if (_npcWalker != null)
            {
                _npcWalker.GoToLastPointAndTalk();
            }

            yield return _burnDurationWait;

            SetBurnedState();

            if (_npcWalker != null)
            {
                _npcWalker.ReturnToPatrol();
            }

            _burnCoroutine = null;
        }

        private void SetNormalState()
        {
            if (_normalHay != null)
            {
                _normalHay.SetActive(true);
            }

            if (_burntHay != null)
            {
                _burntHay.SetActive(false);
            }

            if (_fireParticles != null)
            {
                foreach (var ps in _fireParticles)
                {
                    ps.Stop();
                    ps.gameObject.SetActive(false);
                }
            }
        }

        private void SetBurnedState()
        {
            if (_normalHay != null)
            {
                _normalHay.SetActive(false);
            }

            if (_burntHay != null)
            {
                _burntHay.SetActive(true);
            }

            if (_fireParticles != null)
            {
                foreach (var ps in _fireParticles)
                {
                    ps.Stop();
                    ps.gameObject.SetActive(false);
                }
            }

            _objectiveTarget.gameObject.SetActive(false);
        }

        private void OnTargetReached()
        {

            _burnCoroutine = StartCoroutine(BurnRoutine());
        }
    }
}
