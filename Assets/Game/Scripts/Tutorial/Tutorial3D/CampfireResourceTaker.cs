using UnityEngine;
using Player;
using Loot;
using DG.Tweening;
using UnloadingArea;

namespace Interactables
{
    public class CampfireResourceTaker : LootInteractor
    {
        [Header("Settings")]
        [SerializeField] private LootType _targetLootType;
        [Tooltip("Сколько всего ресурсов нужно забрать. Поставьте большое число (например 999), чтобы забрать всё из рюкзака.")]
        [SerializeField] private int _amountToTake = 4;

        [Header("Visuals")]
        [Tooltip("Партикал, который зажжется после завершения разгрузки")]
        [SerializeField] private ParticleSystem _collectParticle;

        private UnloadingAreaImpacter _player;
        private UnloadRequirement _requirement;
        private Collider _collider;
        private Tween _transferDelayTween;
        private bool _isRunning;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
        }

        private void OnEnable()
        {
            _collectParticle.Stop();
            _collectParticle.gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            StopUnloading();
            base.OnDisable();
        }

        private void OnTriggerEnter(Collider other) => TryStartUnloading(other);
        private void OnTriggerStay(Collider other) => TryStartUnloading(other);

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out UnloadingAreaImpacter player) && player == _player)
            {
                StopUnloading();
            }
        }

        private void TryStartUnloading(Collider other)
        {
            if (_isRunning) return;

            if (!other.TryGetComponent(out UnloadingAreaImpacter player))
                return;

            // Проверяем, есть ли у игрока нужный ресурс
            if (player.BackpackStacks != null && player.BackpackStacks.GetAmount(_targetLootType) > 0)
            {
                StartUnloading(player);
            }
        }

        private void StartUnloading(UnloadingAreaImpacter player)
        {
            _player = player;
            _isRunning = true;

            // Создаем требование на основе данных из инспектора
            _requirement = new UnloadRequirement(_targetLootType, _amountToTake);

            ProcessNextTransfer();
        }

        private void StopUnloading()
        {
            _isRunning = false;
            _transferDelayTween?.Kill();
            _transferDelayTween = null;
            _player = null;
            _requirement = null;
        }

        private void ProcessNextTransfer()
        {
            _transferDelayTween = null;

            if (!_isRunning || _player == null || _player.BackpackStacks == null || _requirement == null)
            {
                StopUnloading();
                return;
            }

            // Если рюкзак пуст или мы забрали нужное количество (указанное в инспекторе) — заканчиваем
            if (_player.BackpackStacks.GetAmount(_targetLootType) <= 0 || _requirement.IsComplete)
            {
                FinishUnloading();
                return;
            }

            // Забираем 1 предмет
            bool started = TryTransferOne(_player.BackpackStacks, _requirement, null, OnTransferCompleted);

            if (started)
            {
                ScheduleNextTransfer();
            }
            else
            {
                FinishUnloading();
            }
        }

        protected override void OnAccepted(LootRequirementBase requirement, int amount, PlayerWallet wallet)
        {
            if (requirement is not UnloadRequirement unloadRequirement) return;

            unloadRequirement.AddUnloaded(amount);
        }

        private void OnTransferCompleted(bool success)
        {
            if (!_isRunning || _requirement == null) return;

            if (!HasActiveTransfers && (_requirement.IsComplete || _player.BackpackStacks.GetAmount(_targetLootType) <= 0))
            {
                FinishUnloading();
            }
        }

        private void ScheduleNextTransfer()
        {
            if (!_isRunning) return;

            float delay = Mathf.Max(0.01f, BetweenItemsDelay);
            _transferDelayTween = DOVirtual.DelayedCall(delay, ProcessNextTransfer).SetRecyclable(false);
        }

        private void FinishUnloading()
        {
            if (HasActiveTransfers) return;

            _isRunning = false;
            _player = null;
            _collider.enabled = false;
            // Зажигаем партикал
            if (_collectParticle != null)
            {
                _collectParticle.gameObject.SetActive(true);
                _collectParticle.Play();
            }
        }
    }
}