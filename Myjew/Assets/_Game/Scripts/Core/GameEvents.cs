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
        public static void Catch(PlayerController player)
        {
            if (!player || player.SnowProtected || player.State == PlayerState.Dead) return;
            OnPlayerCaught?.Invoke(player);
        }
    }
}
