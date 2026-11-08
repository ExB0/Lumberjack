using UnityEngine;
using Player;

[RequireComponent(typeof(Collider))]
public class AxePickup : MonoBehaviour
{
    [Tooltip("Эффект или звук при подборе (необязательно)")]
    [SerializeField] private GameObject _pickupEffect;

    private bool _isPickedUp = false;
    private Collider _triggerCollider;
    private FlyingAxe _flyingAxe;
    private ParticleSystem _particleSystem;

    private void Awake()
    {
        _triggerCollider = GetComponent<Collider>();
        _flyingAxe = GetComponentInChildren<FlyingAxe>();
        _particleSystem = GetComponentInChildren<ParticleSystem>();
        _triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isPickedUp)
            return;

        if (other.TryGetComponent(out Harvester harvester) == false)
            return;

        _isPickedUp = true;
        _triggerCollider.enabled = false;

        if (_flyingAxe == null)
        {
            Debug.LogWarning("На топоре нет компонента FlyingAxe!");
            harvester.EquipAxe();
            Destroy(gameObject);
            return;
        }

        _flyingAxe.Launch(other.transform, () =>
        {
            harvester.EquipAxe();

            if (_particleSystem == null)
            {
                Debug.LogWarning("Нет компонента ParticleSystem!");
                return;
            }

            _particleSystem.gameObject.SetActive(false);
        });
    }
}