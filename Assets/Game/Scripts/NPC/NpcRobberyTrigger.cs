using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Controller;
using Player;
using Movement;
using Levels;

namespace NPC
{
    public class NpcRobberyTrigger : MonoBehaviour
    {
        [Header("UI Elements")]
        [Tooltip("Панель с текстом, которая будет появляться")]
        [SerializeField] private CanvasGroup _panelCanvasGroup;
        [SerializeField] private LevelObjectiveTarget _target;

        [Tooltip("Белый экран на весь экран для эффекта 'просветления'")]
        [SerializeField] private Image _whiteFlashScreen;

        [Header("Settings")]
        [SerializeField] private float _fadeDuration = 0.5f;
        [SerializeField] private float _flashDuration = 1f;
        [SerializeField] private float _waitBeforeAction = 1.5f;

        private bool _isNpcReady = false;
        private GameObject _npcObject;
        private bool _hasTriggered = false;

        private WaitForSeconds _waitBeforeActionWait;

        private void Awake()
        {
            _waitBeforeActionWait = new WaitForSeconds(_waitBeforeAction);
        }

        private void Start()
        {
            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.alpha = 0f;
            }

            if (_whiteFlashScreen != null)
            {
                _whiteFlashScreen.color = new Color(1, 1, 1, 0);
            }
        }

        private void OnEnable()
        {
            //if (YG2.saves.QuestCompleted)
            //{
            //    _target.gameObject.SetActive(false);
            //}
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out WaypointWalker walker))
            {
                _isNpcReady = true;
                _npcObject = walker.gameObject;
                return;
            }

            if (other.TryGetComponent(out Mover mover))
            {
                if (!_isNpcReady)
                {
                    return;
                }
                if (_hasTriggered)
                {
                    return;
                }

                var wallet = mover.GetComponentInChildren<PlayerWallet>();
                if (wallet == null)
                {
                    return;
                }

                _hasTriggered = true;
                StartCoroutine(PlayCutsceneRoutine(mover, wallet));
            }
        }

        private IEnumerator PlayCutsceneRoutine(Mover mover, PlayerWallet wallet)
        {
            mover.SetMovementBlocked(true);

            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.gameObject.SetActive(true);
                yield return _panelCanvasGroup.DOFade(1f, _fadeDuration).WaitForCompletion();
            }

            yield return _waitBeforeActionWait;

            int allMoney = wallet.Money;
            if (allMoney > 0)
            {
                wallet.TrySpend(allMoney);
            }

            if (_whiteFlashScreen != null)
            {
                _whiteFlashScreen.gameObject.SetActive(true);
                yield return _whiteFlashScreen.DOFade(1f, _flashDuration).WaitForCompletion();

                if (_npcObject != null)
                {
                    _npcObject.SetActive(false);
                }

                yield return _whiteFlashScreen.DOFade(0f, _flashDuration).WaitForCompletion();
                _whiteFlashScreen.gameObject.SetActive(false);
            }
            else
            {
                if (_npcObject != null)
                {
                    _npcObject.SetActive(false);
                }
            }

            if (_panelCanvasGroup != null)
            {
                yield return _panelCanvasGroup.DOFade(0f, _fadeDuration).WaitForCompletion();
                _panelCanvasGroup.gameObject.SetActive(false);
            }

            mover.SetMovementBlocked(false);
            Destroy(gameObject);
        }
    }
}
