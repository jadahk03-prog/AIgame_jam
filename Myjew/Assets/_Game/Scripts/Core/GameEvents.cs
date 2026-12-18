using System;
using UnityEngine;
using LightEscape.Player;

namespace LightEscape.Core
{
    public static class GameEvents
    {
        public static event Action<PlayerController> OnPlayerCaught;
        public static event Action<Vector2> OnHint;
        public static void Hint(Vector2 direction) => OnHint?.Invoke(direction);
        // 재시작 페이드가 가장 하얄 때, 플레이어를 체크포인트로 옮긴 직후 호출된다.
        public static event Action<PlayerController> OnRespawn;
        public static void Respawn(PlayerController player) => OnRespawn?.Invoke(player);
        public static void Catch(PlayerController player)
        {
            if (!player || player.SnowProtected || player.State == PlayerState.Dead) return;
            OnPlayerCaught?.Invoke(player);
        }
    }
}
