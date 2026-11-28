using UnityEngine;
using Player;
using Audio;

namespace Player.Toolkit
{
    [RequireComponent(typeof(Collider))]
    public class AxePickup : MonoBehaviour
    {
        private bool _isPickedUp = false;
        private Collider _triggerCollider;
        private FlyingAxe _flyingAxe;
        private ParticleSystem _particleSystem;
        private Voiceover _voiceover;

        private void Awake()
        {
            _triggerCollider = GetComponent<Collider>();
            _flyingAxe = GetComponentInChildren<FlyingAxe>();
            _particleSystem = GetComponentInChildren<ParticleSystem>();
            _voiceover = GetComponentInChildren<Voiceover>();

            _triggerCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPickedUp)
            {
                return;
            }

            if (other.TryGetComponent(out Harvester harvester) == false)
            {
                return;
            }

            _isPickedUp = true;
            _triggerCollider.enabled = false;

            if (_flyingAxe == null)
            {
                Debug.LogWarning("На топоре нет компонента FlyingAxe!");
                harvester.EquipAxe();
                Destroy(gameObject);
                return;
            }

            if (_voiceover != null)
            {
                _voiceover.Play();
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
}
