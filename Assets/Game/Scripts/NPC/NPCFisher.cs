using UnityEngine;
using System.Collections;

namespace NPC
{
    public class NPCFisher : MonoBehaviour
    {
        private static readonly int s_castHash = Animator.StringToHash("Cast");
        private static readonly int s_biteHash = Animator.StringToHash("Bite");

        [Header("References")]
        [SerializeField] private Animator _animator;

        [SerializeField] private GameObject _fishingRod;

        [Header("Timing Settings (seconds)")]
        [Tooltip("Случайная пауза перед забросом (X - мин, Y - макс)")]
        [SerializeField] private Vector2 _waitBeforeCast = new Vector2(2f, 5f);

        [Tooltip("Случайная пауза ожидания поклевки (X - мин, Y - макс)")]
        [SerializeField] private Vector2 _waitForBite = new Vector2(5f, 15f);

        [Tooltip("Время, отведенное на анимацию вытягивания рыбы")]
        [SerializeField, Min(0.1f)] private float _durationOfPulling = 4f;

        [Header("Animation Sync Settings")]
        [Tooltip("Задержка после появления удочки в руке, перед началом анимации заброса")]
        [SerializeField, Min(0f)] private float _rodEquipDelay = 0.3f;

        [Tooltip("Время, за которое проигрывается анимация заброса (Cast) до ожидания")]
        [SerializeField, Min(0.1f)] private float _castAnimationTime = 2.5f;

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

                _animator.SetTrigger(s_castHash);

                yield return _castAnimationTimeWait;

                float biteDelay = Random.Range(_waitForBite.x, _waitForBite.y);
                yield return new WaitForSeconds(biteDelay);

                _animator.SetTrigger(s_biteHash);

                yield return _durationOfPullingWait;

                if (_fishingRod != null)
                {
                    _fishingRod.SetActive(false);
                }
            }
        }
    }
}