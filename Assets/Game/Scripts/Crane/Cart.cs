using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class Cart : MonoBehaviour
{
    [Header("Настройки в инспекторе")]
    [Tooltip("Блоки, которые изначально лежат в тележке. Заполните в инспекторе.")]
    [SerializeField] private Block[] _initialBlocks;

    [Tooltip("Точка, в которой кран забирает блок. Сюда будет вставать следующий блок.")]
    [SerializeField] private Transform _targetPosition;

    [Tooltip("Время сдвига тележки в секундах.")]
    [SerializeField] private float _moveDuration = 0.5f;

    [Header("Настройки вместимости")]
    [Tooltip("Максимальное количество блоков в тележке")]
    [SerializeField] private int _maxCapacity = 3;

    private Queue<Block> _blocksQueue;

    public int BlocksCount => _blocksQueue.Count;

    // События, на которые будет подписываться менеджер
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
            Debug.Log(_blocksQueue.Count);
            // Если тележка опустела
            if (_blocksQueue.Count == 0)
            {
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

            float offsetX = _targetPosition.position.x - nextBlock.transform.position.x;

            transform.DOMoveX(transform.position.x + offsetX, _moveDuration).SetEase(Ease.InOutQuad);
        }
    }

    public void ResetCart()
    {
        _blocksQueue = new Queue<Block>(_initialBlocks);

        foreach (var block in _initialBlocks)
        {
            if (block != null)
                block.gameObject.SetActive(false);
        }

        if (_targetPosition != null)
        {
            transform.DOMoveX(_targetPosition.position.x, _moveDuration).SetEase(Ease.InOutQuad);
        }
    }

    public Block Peek()
    {
        if (_blocksQueue.Count > 0)
            return _blocksQueue.Peek();

        return null;
    }

    public void Enqueue(Block block)
    {
        // Добавляем проверку на вместимость
        if (block != null && _blocksQueue.Count < _maxCapacity)
        {
            _blocksQueue.Enqueue(block);

            // Если тележка заполнена
            if (_blocksQueue.Count >= _maxCapacity)
            {
                OnCartFull?.Invoke();
            }
        }
    }

    public bool HasBlocks()
    {
        return _blocksQueue.Count > 0;
    }
}