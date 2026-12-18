using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 찬 바다의 숨 게이지. 값은 칸 단위(0~cells).
    [RequireComponent(typeof(PlayerController))]
    public sealed class BreathMeter : MonoBehaviour
    {
        [SerializeField, Min(1)] int cells = 3;
        [SerializeField, Min(.1f)] float secondsPerCell = 1.2f, refillPerCell = .5f;
        PlayerController player;

        public int Cells => cells;
        public float Value { get; private set; }
        public bool Empty => Value <= 0;
        public bool CanDive => Value > .05f;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            Value = cells;
        }

        void OnEnable() => GameEvents.OnRespawn += Refill;
        void OnDisable() => GameEvents.OnRespawn -= Refill;

        void Refill(PlayerController who)
        {
            if (who == player) Value = cells;
        }

        void Update()
        {
            if (player.State == PlayerState.Dead) return;
            float dt = Time.deltaTime;
            Value = player.State == PlayerState.Underwater
                ? Mathf.Max(0, Value - dt / secondsPerCell)
                : Mathf.Min(cells, Value + dt / refillPerCell);
        }
    }
}
