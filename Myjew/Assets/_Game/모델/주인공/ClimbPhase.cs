using UnityEngine;

namespace LightEscape.Player
{
    /// <summary>
    /// 매달리기 동작을 시간이 아니라 몸의 높이에 맞춰 돌린다.
    /// 오르면 손발이 번갈아 올라가고, 멈추면 멈추고, 내려가면 거꾸로 움직여 잡은 손이 미끄러지지 않는다.
    /// </summary>
    public sealed class ClimbPhase : StateMachineBehaviour
    {
        static readonly int Phase = Animator.StringToHash("ClimbPhase");
        [SerializeField] float metersPerCycle = 1.117f;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo info, int layer) => Follow(animator);
        public override void OnStateUpdate(Animator animator, AnimatorStateInfo info, int layer) => Follow(animator);

        void Follow(Animator animator) =>
            animator.SetFloat(Phase, Mathf.Repeat(animator.transform.position.y / metersPerCycle, 1));
    }
}
