using UnityEngine;

namespace LightEscape.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerSamplePoints : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float head = .87f, chest = .44f, feet = .08f;
        [SerializeField, Range(0, .25f)] float backOffset = .19f;
        CharacterController motor;
        PlayerController player;
        public bool SnowProtected => player && player.SnowProtected;

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
        }

        // 좌우를 돌아봐도 빛이 닿는 등 쪽(화면 안쪽)의 표본 위치는 유지한다. 모퉁이를 돌면 안쪽 방향도 같이 돈다.
        Vector3 Point(float fraction) => transform.TransformPoint(
            motor.center + Vector3.up * ((fraction - .5f) * motor.height)) +
            LightEscape.Core.RailFrame.DepthOf(player ? player.RailDirection : Vector3.right) * backOffset;

        // 줄 아래 매달려 갈 때: 표본도 누운 몸을 따라 가로로 놓인다(머리 앞·가슴 가운데·발 뒤, 줄 바로 아래 높이).
        bool Prone => player && player.State == PlayerState.Rope;
        Vector3 Lying(float along) => transform.position + Vector3.up * .3f + player.RailDirection * along +
            LightEscape.Core.RailFrame.DepthOf(player.RailDirection) * backOffset;

        public Vector3 Head => Prone ? Lying(Mathf.Sign(Vector3.Dot(transform.forward,player.RailDirection)) * .75f) : Point(head);
        public Vector3 Chest => Prone ? Lying(0) : Point(chest);
        public Vector3 Feet => Prone ? Lying(-Mathf.Sign(Vector3.Dot(transform.forward,player.RailDirection)) * .75f) : Point(feet);
        // 몸 가장자리(진행 방향 앞뒤) 표본. 엄격한 빛이 "살짝 걸친" 몸을 잡아낼 때 쓴다.
        public Vector3 Edge(bool upper, float sign) => Point(upper ? head : chest) +
            (player ? player.RailDirection : Vector3.right) * (.21f * sign);
    }
}
