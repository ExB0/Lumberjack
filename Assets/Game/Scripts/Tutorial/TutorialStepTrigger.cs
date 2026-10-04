using Player;
using UnityEngine;

namespace Tutorial
{
    [RequireComponent(typeof(Collider))]
    public class TutorialStepTrigger : MonoBehaviour
    {
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private int _requiredStepIndex;
        [SerializeField] private bool _disableAfterUse = true;

        private void OnCollisionEnter(Collision collision)
        {
            if (_tutorial == null || collision.collider.TryGetComponent(out Harvester _) == false)
                return;

            if (_tutorial.CurrentStepIndex != _requiredStepIndex)
                return;

            _tutorial.CompleteCurrentStep();

            if (_disableAfterUse)
                gameObject.SetActive(false);
        }
    }
}