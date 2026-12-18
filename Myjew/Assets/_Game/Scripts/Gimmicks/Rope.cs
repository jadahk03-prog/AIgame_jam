using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 건물과 건물 사이의 줄. 옥상 끝에서 줄 쪽으로 걸어가면 줄 위에 엎드려 좌우로 기어서 건넌다.
    // 반대편 끝에 닿으면 그 옥상으로 올라선다. 뒤쪽 빨랫줄의 빨래가 군데군데 헬기 빛을 가려 준다.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Rope : MonoBehaviour
    {
        [SerializeField] float startX, endX, ropeY, floorY;
        [SerializeField] float handSpeed = 3.3f, hangDrop = .45f;

        public float StartX => startX;
        public float EndX => endX;
        public float HandSpeed => handSpeed;
        public float BodyY => ropeY - hangDrop;
        public float FloorY => floorY;

        public void Configure(float from, float to, float rope, float floor)
        {
            startX = from;
            endX = to;
            ropeY = rope;
            floorY = floor;
        }

        PlayerController player;
        void Start() => player = FindFirstObjectByType<PlayerController>();

        // 줄을 잡지 않고 건물 사이로 떨어지면 잡힌 것으로 처리해 체크포인트에서 다시 시작한다.
        void Update()
        {
            if (!player || player.State == PlayerState.Dead || player.OnRope) return;
            var p = player.transform.position;
            if (p.x > startX + .1f && p.x < endX - .1f && p.y < floorY - 2.5f) GameEvents.Catch(player);
        }
    }
}
