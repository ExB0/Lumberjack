using UnityEngine;
using Player;

[RequireComponent(typeof(Collider))]
public class AxePickup : MonoBehaviour
{
    [Header("Настройки подбора")]
    [Tooltip("Модель топора, которая исчезнет после подбора")]
    [SerializeField] private GameObject _visualModel;

    [Tooltip("Эффект или звук при подборе (необязательно)")]
    [SerializeField] private GameObject _pickupEffect;

    private void Awake()
    {
        // Принудительно делаем коллайдер триггером
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ищем компонент Harvester на игроке (или его родителях)
        Harvester harvester = other.GetComponentInParent<Harvester>();

        if (harvester != null)
        {
           
            harvester.EquipAxe();

            // Уничтожаем объект топора со сцены
            Destroy(_visualModel);
        }
    }
}