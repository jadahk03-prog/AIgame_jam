using UnityEngine;

namespace LightEscape.Enemies
{
    // 경찰이 걸어갔다가 달려서 돌아온다. 걷기·달리기 동작의 빠르기는 실제로 움직인 속도에 맞춘다.
    // 다른 스크립트가 경찰을 움직일 때는 distance를 0으로 두면 동작만 맞춰 준다.
    [RequireComponent(typeof(Animator))]
    public sealed class PoliceWalk : MonoBehaviour
    {
        [SerializeField] float distance = 6, walkSpeed = 1.3f, runSpeed = 3.4f;
        [SerializeField] float acceleration = 6, pause = 1.2f, turnSpeed = 270;
        const float WalkClip = 1.3f, RunClip = 2.65f;   // 동작이 1배속일 때의 속도(m/s)
        static readonly int Speed = Animator.StringToHash("Speed"),
            WalkRate = Animator.StringToHash("WalkRate"), RunRate = Animator.StringToHash("RunRate");
        Animator animator;
        Vector3 from, to, last;
        bool back;
        float wait, pace, smooth;

        void Start()
        {
            animator = GetComponent<Animator>();
            from = last = transform.position;
            to = from + transform.forward * distance;
        }

        void Update()
        {
            if (distance <= 0 || Time.deltaTime <= 0) return;
            if (wait > 0) { wait -= Time.deltaTime; return; }
            var way = (back ? from : to) - transform.position;
            way.y = 0;
            float left = way.magnitude;
            if (left < .02f) { back = !back; wait = pause; pace = 0; return; }
            var look = Quaternion.LookRotation(way);
            transform.rotation = Quaternion.RotateTowards(transform.rotation,look,turnSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation,look) > 20) return;
            // 멈출 자리에 가까워지면 미리 속도를 줄인다.
            float top = Mathf.Min(back ? runSpeed : walkSpeed,Mathf.Sqrt(2 * acceleration * left) + .05f);
            pace = Mathf.MoveTowards(pace,top,acceleration * Time.deltaTime);
            transform.position += way / left * Mathf.Min(pace * Time.deltaTime,left);
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            var step = transform.position - last;
            last = transform.position;
            step.y = 0;
            float now = step.magnitude / Time.deltaTime;
            smooth = Mathf.Lerp(smooth,now,1 - Mathf.Exp(-16 * Time.deltaTime));
            animator.SetFloat(Speed,smooth);
            animator.SetFloat(WalkRate,Mathf.Clamp(now / WalkClip,.4f,2.4f));
            animator.SetFloat(RunRate,Mathf.Clamp(now / RunClip,.6f,1.8f));
        }
    }
}
