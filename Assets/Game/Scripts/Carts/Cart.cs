
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Crane;

namespace Carts
{
    public class Cart : MonoBehaviour
    {
        [Header("Настройки в инспекторе")]
        [Tooltip("Блоки, которые изначально лежат в тележке")]
        [SerializeField] private Block[] _initialBlocks;

        [Tooltip("Точка, в которой кран забирает блок")]
        [SerializeField] private Transform _targetPosition;

        [Tooltip("Время сдвига тележки")]
        [SerializeField] private float _moveDuration = 0.5f;

        private Queue<Block> _blocksQueue;

        public int BlocksCount => _blocksQueue.Count;

        public event Action OnCartEmpty;

        private void Awake()
        {
            _blocksQueue = new Queue<Block>(_initialBlocks);
        }

        public bool TryDequeue(out Block block)
        {
            if (_blocksQueue.Count > 0)
            {
                block = _blocksQueue.Dequeue();

                MoveToNextBlock();

                if (_blocksQueue.Count == 0)
                {
                    OnCartEmpty?.Invoke();
                }

                return true;
            }

            block = null;
            return false;
        }

        public void ResetCart()
        {
            transform.DOKill();

            _blocksQueue = new Queue<Block>(_initialBlocks);

            foreach (Block block in _blocksQueue)
            {
                if (block != null)
                {
                    block.gameObject.SetActive(false);
                }
            }
        }

        private void MoveToNextBlock()
        {
            if (_blocksQueue.Count > 0)
            {
                if (_targetPosition == null)
                {
                    Debug.LogError("[Cart] Точка захвата (_targetPosition) не назначена в инспекторе!", this);
                    return;
                }

                Block nextBlock = _blocksQueue.Peek();

                float targetCartX = _targetPosition.position.x - nextBlock.transform.localPosition.x;

                transform.DOKill();

                transform.DOMoveX(targetCartX, _moveDuration).SetEase(Ease.InOutQuad);
            }
        }
    }
}
