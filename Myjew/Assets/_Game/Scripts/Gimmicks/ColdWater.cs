using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 보트를 놓치고 찬 바다에 빠지면 잡힌 것과 같이 재시작한다 (매달린 동안은 콜라이더가 꺼져 있어 무관).
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ColdWater : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out var player)) GameEvents.Catch(player);
        }
    }
}
