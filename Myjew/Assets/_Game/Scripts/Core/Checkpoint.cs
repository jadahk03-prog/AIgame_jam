using UnityEngine;

namespace LightEscape.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Checkpoint : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<CheckpointManager>(out var manager))
                manager.Activate(transform.position);
        }
    }
}
