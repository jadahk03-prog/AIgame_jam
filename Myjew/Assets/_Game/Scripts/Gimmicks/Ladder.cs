using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 건물 벽의 사다리. 아래쪽 트리거에서 ↑(스페이스·W)를 누르면 붙고, ↑/↓로 오르내린다.
    // 꼭대기에 닿으면 옥상(landing)으로 올라선다. 바닥에서 ↓를 누르면 내려온다.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Ladder : MonoBehaviour
    {
        [SerializeField] float bottom, top;
        [SerializeField] Vector3 landing;
        [SerializeField] float climbSpeed = 3.2f;

        public float X => transform.position.x;
        public float Bottom => bottom;
        public float Top => top;
        public Vector3 Landing => landing;
        public float ClimbSpeed => climbSpeed;

        public void Configure(float bottomY, float topY, Vector3 exit)
        {
            bottom = bottomY;
            top = topY;
            landing = exit;
        }
    }
}
