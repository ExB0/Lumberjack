
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class Cart : MonoBehaviour
{
    [Header("Настройки в инспекторе")]
    [Tooltip("Блоки, которые изначально лежат в тележке")]
    [SerializeField] private Block[] _initialBlocks;

    [Tooltip("Точка, в которой кран забирает блок")]
    [SerializeField] private Transform _targetPosition;

    [Tooltip("Время сдвига тележки")]
    [SerializeField] private float _moveDuration = 0.5f;

    [Header("Настройки вместимости")]
    [SerializeField] private int _maxCapacity = 3;

    private Queue<Block> _blocksQueue;

    public int BlocksCount => _blocksQueue.Count;

    public event Action OnCartEmpty;
    public event Action OnCartFull;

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
                Debug.Log("[Cart] Все блоки забраны. Телега заполнена.");

                OnCartEmpty?.Invoke();
            }

            return true;
        }

        block = null;
        return false;
    }

    public void MoveToNextBlock()
    {
        if (_blocksQueue.Count > 0)
        {
            if (_targetPosition == null)
            {
                Debug.LogError("[Cart] Точка захвата (_targetPosition) не назначена в инспекторе!", this);
                return;
            }

            Block nextBlock = _blocksQueue.Peek();

            // ВЫЧИСЛЯЕМ АБСОЛЮТНУЮ ЦЕЛЬ:
            // Берем X точки захвата и вычитаем локальный X блока (то, насколько он смещен от центра тележки).
            // Это дает нам точную координату X, в которой должна оказаться тележка.
            float targetCartX = _targetPosition.position.x - nextBlock.transform.localPosition.x;

            // Останавливаем предыдущую анимацию движения (чтобы они не спорили)
            transform.DOKill();

            // Едем в рассчитанную точку
            transform.DOMoveX(targetCartX, _moveDuration).SetEase(Ease.InOutQuad);
        }
    }

    public void ResetCart()
    {
        transform.DOKill();

        _blocksQueue = new Queue<Block>(_initialBlocks);

        foreach (Block block in _blocksQueue)
        {
            if (block != null)
                block.gameObject.SetActive(false);
        }

        Debug.Log(
            $"[Cart] Очередь восстановлена. Блоков: {_blocksQueue.Count}"
        );
    }

    public Block Peek()
    {
        if (_blocksQueue.Count > 0)
            return _blocksQueue.Peek();

        return null;
    }

    public void Enqueue(Block block)
    {
        if (block == null)
            return;

        if (_blocksQueue.Count >= _maxCapacity)
            return;

        _blocksQueue.Enqueue(block);

        if (_blocksQueue.Count >= _maxCapacity)
            OnCartFull?.Invoke();
    }

    public bool HasBlocks()
    {
        return _blocksQueue.Count > 0;
    }
}
