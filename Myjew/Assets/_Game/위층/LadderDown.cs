using LightEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightEscape.Gimmicks
{
    /// <summary>
    /// 바닥 구멍으로 내려가는 사다리. 달려와 손잡이에 닿거나 앉기(↓)를 누르면 저절로 넘어가 매달린다.
    /// 앉기(↓)나 오던 방향키(→)로 내려가고, 점프(↑)로 올라온다. 이 오브젝트의 위치가 사다리 꼭대기(바닥 높이)다.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class LadderDown : MonoBehaviour
    {
        [SerializeField] float length = 9, speed = 2.3f, side = .42f, reach = .8f, mountSeconds = .75f;
        const float FirstStep = 1.15f;

        enum Mode { Idle, Mount, Climb, Exit }
        Mode state;
        PlayerController player;
        CharacterController motor;
        Animator body;
        InputAction move, jump, crouch;
        Vector3 from;
        Quaternion fromAngle;
        float depth, blend, cooldown;

        public bool Holding => state != Mode.Idle;
        public void Configure(float value) => length = value;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (!player) { enabled = false; return; }
            motor = player.GetComponent<CharacterController>();
            var map = player.GetComponent<PlayerInput>().actions.FindActionMap("Player",true);
            move = map.FindAction("Move",true);
            jump = map.FindAction("Jump",true);
            crouch = map.FindAction("Crouch",true);
            foreach (var candidate in player.GetComponentsInChildren<Animator>())
                if (candidate.runtimeAnimatorController) body = candidate;
        }

        void OnDisable()
        {
            if (state != Mode.Idle) Release();
        }

        Vector3 Rung(float d) => transform.position + new Vector3(side,-d + Mathf.Abs(Mathf.Sin(d * 4.5f)) * .06f,0);

        void Take()
        {
            player.enabled = false;
            motor.enabled = false;
            from = player.transform.position;
            fromAngle = player.transform.rotation;
            blend = 0;
        }

        void Release()
        {
            state = Mode.Idle;
            cooldown = .4f;
            if (!player) return;
            motor.enabled = true;
            player.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            cooldown -= dt;
            if (state != Mode.Idle && player.State == PlayerState.Dead) { Release(); return; }
            float x = move.ReadValue<Vector2>().x;
            bool down = crouch.IsPressed() || x > .1f;
            bool up = jump.IsPressed();
            var facing = Quaternion.LookRotation(Vector3.left);
            if (state == Mode.Idle)
            {
                if (cooldown > 0 || !player.enabled || (player.State != PlayerState.Normal && player.State != PlayerState.Crouch)) return;
                var offset = player.transform.position - transform.position;
                if (down && motor.isGrounded && Mathf.Abs(offset.y) < .4f && offset.x > -reach && offset.x < .5f)
                {
                    Take();
                    state = Mode.Mount;
                }
                else if (up && Mathf.Abs(offset.y + length) < .5f && Mathf.Abs(offset.x - side) < .6f)
                {
                    Take();
                    depth = length - .05f;
                    state = Mode.Climb;
                }
            }
            else if (state == Mode.Mount)
            {
                // 손잡이 사이로 몸을 넘긴 다음 발부터 내려간다.
                blend = Mathf.MoveTowards(blend,1,dt / mountSeconds);
                var end = Rung(FirstStep);
                float across = Mathf.SmoothStep(0,1,blend / .6f), drop = Mathf.SmoothStep(0,1,(blend - .35f) / .65f);
                player.transform.position = new Vector3(Mathf.Lerp(from.x,end.x,across),Mathf.Lerp(from.y,end.y,drop),Mathf.Lerp(from.z,end.z,across));
                player.transform.rotation = Quaternion.Slerp(fromAngle,facing,across);
                if (blend < 1) return;
                depth = FirstStep;
                state = Mode.Climb;
            }
            else if (state == Mode.Climb)
            {
                depth += (up ? -1 : down ? 1 : 0) * speed * dt;
                blend = Mathf.MoveTowards(blend,1,dt / .2f);
                if (depth >= length)
                {
                    player.transform.position = transform.position + new Vector3(side,-length + .02f,0);
                    Release();
                    return;
                }
                if (depth < FirstStep && up)
                {
                    Take();
                    state = Mode.Exit;
                    return;
                }
                player.transform.position = Vector3.Lerp(from,Rung(depth),blend);
                player.transform.rotation = Quaternion.Slerp(player.transform.rotation,facing,blend);
            }
            else
            {
                blend = Mathf.MoveTowards(blend,1,dt / mountSeconds);
                float rise = Mathf.SmoothStep(0,1,blend / .65f), across = Mathf.SmoothStep(0,1,(blend - .4f) / .6f);
                player.transform.position = new Vector3(Mathf.Lerp(from.x,transform.position.x - reach - .25f,across),
                    Mathf.Lerp(from.y,transform.position.y + .02f,rise),from.z);
                if (blend >= 1) Release();
            }
        }

        // PlayerVisual이 매 프레임 끄므로 그 뒤에 매달린 자세를 켠다.
        void LateUpdate()
        {
            if (body && (state == Mode.Climb || (state != Mode.Idle && blend > .45f))) body.SetBool("IsHanging",true);
        }
    }
}
