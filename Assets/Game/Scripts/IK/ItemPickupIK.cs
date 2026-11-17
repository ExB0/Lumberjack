using Player;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ItemPickupIK : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("Тег объекта, который может подобрать предмет (обычно Player)")]
    [SerializeField] private string _playerTag = "Player";

    [Header("Pickup")]
    [Tooltip("Скорость изменения веса в секунду (1 = за 1 секунду)")]
    [SerializeField] private float _pickupSpeed = 0.5f;

    [Tooltip("Сбрасывать вес, если игрок вышел из триггера до полного подбора")]
    [SerializeField] private bool _resetOnExit = true;

    private ProceduralIK _ik;
    private float _currentWeight;
    private bool _isPicking;

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Harvester harvester) == false) 
            return;

        var ik = harvester.GetComponentInParent<ProceduralIK>();

        if (ik == null)
            return;

        _ik = ik;
        _isPicking = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out Harvester harvester) == false)
            return;

        if (harvester.GetComponentInParent<ProceduralIK>() != _ik)
            return;

        _isPicking = false;
    }

    private void Update()
    {
        if (_ik == null)
            return;

        if (!_isPicking && !_resetOnExit)
            return;

        float dir = _isPicking ? 1f : -1f;
        _currentWeight = Mathf.Clamp01(_currentWeight + dir * _pickupSpeed * Time.deltaTime);
        _ik.SetRightHandPositionWeight(_currentWeight);

        if (_isPicking && _currentWeight >= 1f)
        {
            CompletePickup();
        }
        else if (!_isPicking && _currentWeight <= 0f)
        {
            _ik = null;
        }
    }

    private void CompletePickup()
    {
        // Сбрасываем значение и отвязываемся
        _ik.SetRightHandPositionWeight(0f);
        _ik = null;
        _currentWeight = 0f;
        _isPicking = false;

        Destroy(gameObject);
    }
}