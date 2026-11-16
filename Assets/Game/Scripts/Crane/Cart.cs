using System.Collections.Generic;
using UnityEngine;

public class Cart : MonoBehaviour
{
    [Header("Настройки в инспекторе")]
    [Tooltip("Блоки, которые изначально лежат в тележке. Заполните в инспекторе.")]
    [SerializeField] private Block[] _initialBlocks;

    // Внутренняя очередь для работы
    private Queue<Block> _blocksQueue;

    public int Count => _blocksQueue.Count;

    private void Awake()
    {
        // Инициализируем очередь, закидывая в нее все блоки из массива.
        // Перекладываем в том порядке, в котором они указаны в инспекторе.
        _blocksQueue = new Queue<Block>(_initialBlocks);
    }

    /// <summary>
    /// Пытается достать следующий блок из очереди (удаляя его из тележки).
    /// </summary>
    /// <param name="block">Блок, который достали (будет null, если очередь пуста)</param>
    /// <returns>true, если блок успешно извлечен</returns>
    public bool TryDequeue(out Block block)
    {
        if (_blocksQueue.Count > 0)
        {
            block = _blocksQueue.Dequeue();
            return true;
        }

        block = null;
        return false;
    }

    /// <summary>
    /// Смотрит на следующий блок в очереди, но не забирает его.
    /// </summary>
    /// <returns>Следующий блок (или null, если очередь пуста)</returns>
    public Block Peek()
    {
        if (_blocksQueue.Count > 0)
            return _blocksQueue.Peek();

        return null;
    }

    /// <summary>
    /// Добавляет новый блок в конец очереди (например, если тележку пополнили).
    /// </summary>
    public void Enqueue(Block block)
    {
        if (block != null)
            _blocksQueue.Enqueue(block);
    }

    /// <summary>
    /// Проверяет, есть ли блоки в тележке.
    /// </summary>
    public bool HasBlocks()
    {
        return _blocksQueue.Count > 0;
    }
}