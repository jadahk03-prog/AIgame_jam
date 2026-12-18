using UnityEngine;

namespace LightEscape.Gimmicks
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class SnowDrift : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float duration = 4;
        public float Duration => duration;
    }
}
