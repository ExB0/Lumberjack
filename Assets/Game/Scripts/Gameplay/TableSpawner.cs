using Animations;
using DG.Tweening;
using System.Collections;
using UnityEngine;

namespace Gameplay
{
    public class TableSpawner : MonoBehaviour
    {
        private const float BetweenTablesDelaySeconds = 0.1f;
        private readonly WaitForSeconds _betweenTablesDelay = new WaitForSeconds(BetweenTablesDelaySeconds);

        [SerializeField] private LevitationAnimation _tablePrefab;
        [SerializeField] private Transform _mainTable;
        [SerializeField] private float _startDelay = 1f;
        [SerializeField] private float _scaleDuration = 0.4f;
        [SerializeField] private float _moveDuration = 0.6f;
        [SerializeField] private Vector3 _spawnOffset = new(0f, -0.5f, 0f);
        [SerializeField] private Vector3 _leftTargetOffset = new(-3f, 0f, 1f);
        [SerializeField] private Vector3 _rightTargetOffset = new(3f, 0f, 1f);
        [SerializeField] private float _leftRotationY = -15f;
        [SerializeField] private float _rightRotationY = 15f;

        private WaitForSeconds _startDelayWait;

        private void Awake()
        {
            _startDelayWait = new WaitForSeconds(_startDelay);
        }

        private void Start()
        {
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            yield return _startDelayWait;

            SpawnTable(_leftTargetOffset, _leftRotationY);

            yield return _betweenTablesDelay;

            SpawnTable(_rightTargetOffset, _rightRotationY);
        }

        private void SpawnTable(Vector3 targetOffset, float rotationY)
        {
            if (_tablePrefab == null || _mainTable == null)
            {
                return;
            }

            Vector3 spawnPos = _mainTable.TransformPoint(_spawnOffset);
            Vector3 targetPos = _mainTable.TransformPoint(targetOffset);

            Quaternion targetRot = _mainTable.rotation * Quaternion.Euler(0f, rotationY, 0f);

            GameObject table = Instantiate(_tablePrefab.gameObject, spawnPos, targetRot);
            table.transform.localScale = Vector3.zero;

            Sequence seq = DOTween.Sequence();

            seq.Append(table.transform.DOScale(Vector3.one, _scaleDuration).SetEase(Ease.OutBack));
            seq.Join(table.transform.DOMove(targetPos, _moveDuration).SetEase(Ease.OutCubic));

            seq.Join(table.transform.DORotateQuaternion(targetRot, _moveDuration).SetEase(Ease.OutCubic));

            if (table.TryGetComponent(out LevitationAnimation levitationAnimation) == false)
            {
                return;
            }

            seq.Play().OnComplete(() =>
            levitationAnimation.ResumeLevitation());
        }
    }
}