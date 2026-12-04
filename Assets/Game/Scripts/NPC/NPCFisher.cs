using System.Collections;
using UnityEngine;

namespace NPC
{
    public class NPCFisher : MonoBehaviour
    {
        private static readonly int CastHash = Animator.StringToHash("Cast");
        private static readonly int BiteHash = Animator.StringToHash("Bite");

        [SerializeField] private Animator _animator;
        [SerializeField] private GameObject _fishingRod;
        [SerializeField] private Vector2 _waitBeforeCast = new(2f, 5f);
        [SerializeField] private Vector2 _waitForBite = new(5f, 15f);
        [SerializeField]
        [Min(0.1f)]
        private float _durationOfPulling = 4f;
        [SerializeField]
        [Min(0f)]
        private float _rodEquipDelay = 0.3f;
        [SerializeField]
        [Min(0.1f)]
        private float _castAnimationTime = 2.5f;

        private Coroutine _fishingRoutine;
        private WaitForSeconds _castAnimationTimeWait;
        private WaitForSeconds _durationOfPullingWait;
        private WaitForSeconds _rodEquipDelayWait;

        private void Awake()
        {
            _castAnimationTimeWait = new WaitForSeconds(_castAnimationTime);
            _durationOfPullingWait = new WaitForSeconds(_durationOfPulling);
            _rodEquipDelayWait = new WaitForSeconds(_rodEquipDelay);

            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }
        }

        private void OnEnable()
        {
            _fishingRoutine = StartCoroutine(FishingRoutine());
        }

        private void OnDisable()
        {
            if (_fishingRoutine != null)
            {
                StopCoroutine(_fishingRoutine);
            }

            if (_fishingRod != null)
            {
                _fishingRod.SetActive(false);
            }
        }

        private IEnumerator FishingRoutine()
        {
            while (isActiveAndEnabled)
            {
                float delay = Random.Range(_waitBeforeCast.x, _waitBeforeCast.y);

                yield return new WaitForSeconds(delay);

                if (_fishingRod != null)
                {
                    _fishingRod.SetActive(true);
                }

                yield return _rodEquipDelayWait;

                _animator.SetTrigger(CastHash);

                yield return _castAnimationTimeWait;

                float biteDelay = Random.Range(_waitForBite.x, _waitForBite.y);

                yield return new WaitForSeconds(biteDelay);

                _animator.SetTrigger(BiteHash);

                yield return _durationOfPullingWait;

                if (_fishingRod != null)
                {
                    _fishingRod.SetActive(false);
                }
            }
        }
    }
}