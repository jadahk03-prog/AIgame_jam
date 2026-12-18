using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.UI
{
    public sealed class ControlHint : MonoBehaviour
    {
        [SerializeField] Vector2 direction;
        public void Configure(Vector2 value) => direction = value;

        void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<PlayerController>(out _)) return;
            GameEvents.Hint(direction);
            gameObject.SetActive(false);
        }
    }
}
